using FacturaPro.Application.Abstractions;
using FacturaPro.Application.Exceptions;
using FacturaPro.Application.Messaging;
using FacturaPro.Domain.Entities;
using FacturaPro.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Application.Features.Invoices;

public sealed record EmitInvoiceLine(Guid ProductId, int Cantidad);

public sealed record EmitInvoiceCommand(TipoComprobante Tipo, Guid CustomerId, IReadOnlyList<EmitInvoiceLine> Items)
    : ICommand<InvoiceDetailDto>;

public sealed class EmitInvoiceValidator : AbstractValidator<EmitInvoiceCommand>
{
    public EmitInvoiceValidator()
    {
        RuleFor(x => x.Tipo).IsInEnum();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty().WithMessage("El comprobante debe tener al menos un ítem.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.Cantidad).GreaterThan(0);
        });
        RuleFor(x => x.Items).Must(items => items.Select(i => i.ProductId).Distinct().Count() == items.Count)
            .WithMessage("No repita el mismo producto en varias líneas.");
    }
}

public sealed class EmitInvoiceHandler(IAppDbContext db, ICurrentUser user, IClock clock)
    : ICommandHandler<EmitInvoiceCommand, InvoiceDetailDto>
{
    public async Task<InvoiceDetailDto> Handle(EmitInvoiceCommand c, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([c.CustomerId], ct)
            ?? throw new NotFoundException("Cliente", c.CustomerId);

        var ids = c.Items.Select(i => i.ProductId).ToList();
        var products = await db.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var missing = ids.FirstOrDefault(id => !products.ContainsKey(id));
        if (missing != Guid.Empty) throw new NotFoundException("Producto", missing);

        // Siguiente correlativo de la serie. El índice único (Tenant, Serie, Correlativo)
        // y el RowVersion de Product protegen ante emisiones concurrentes.
        var serie = Invoice.SerieFor(c.Tipo);
        var ultimo = await db.Invoices.Where(i => i.Serie == serie).MaxAsync(i => (int?)i.Correlativo, ct) ?? 0;

        var invoice = Invoice.Emitir(user.TenantId, c.Tipo, ultimo + 1, customer,
            c.Items.Select(i => (products[i.ProductId], i.Cantidad)), clock.Now);

        db.Invoices.Add(invoice);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Otro usuario emitió un comprobante o modificó el stock al mismo tiempo. Intente nuevamente.");
        }
        return invoice.ToDetail();
    }
}
