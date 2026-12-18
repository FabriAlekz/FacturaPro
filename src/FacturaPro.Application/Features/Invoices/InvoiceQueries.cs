using FacturaPro.Application.Abstractions;
using FacturaPro.Application.Exceptions;
using FacturaPro.Application.Messaging;
using FacturaPro.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Application.Features.Invoices;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed record ListInvoicesQuery(TipoComprobante? Tipo, DateTime? Desde, DateTime? Hasta, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<InvoiceSummaryDto>>;

public sealed class ListInvoicesValidator : AbstractValidator<ListInvoicesQuery>
{
    public ListInvoicesValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class ListInvoicesHandler(IAppDbContext db) : IQueryHandler<ListInvoicesQuery, PagedResult<InvoiceSummaryDto>>
{
    public async Task<PagedResult<InvoiceSummaryDto>> Handle(ListInvoicesQuery q, CancellationToken ct)
    {
        var query = db.Invoices.AsNoTracking().Include(i => i.Customer).AsQueryable();
        if (q.Tipo is not null) query = query.Where(i => i.Tipo == q.Tipo);
        if (q.Desde is not null) query = query.Where(i => i.FechaEmision >= q.Desde);
        if (q.Hasta is not null) query = query.Where(i => i.FechaEmision < q.Hasta.Value.Date.AddDays(1));

        var total = await query.CountAsync(ct);
        var page = await query.OrderByDescending(i => i.FechaEmision).ThenByDescending(i => i.Correlativo)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct);
        return new PagedResult<InvoiceSummaryDto>(page.Select(i => i.ToSummary()).ToList(), q.Page, q.PageSize, total);
    }
}

public sealed record GetInvoiceQuery(Guid Id) : IQuery<InvoiceDetailDto>;

public sealed class GetInvoiceHandler(IAppDbContext db) : IQueryHandler<GetInvoiceQuery, InvoiceDetailDto>
{
    public async Task<InvoiceDetailDto> Handle(GetInvoiceQuery q, CancellationToken ct)
    {
        var invoice = await db.Invoices.AsNoTracking().Include(i => i.Customer).Include(i => i.Items)
            .SingleOrDefaultAsync(i => i.Id == q.Id, ct) ?? throw new NotFoundException("Comprobante", q.Id);
        return invoice.ToDetail();
    }
}

public sealed record InvoiceXml(string FileName, string Content);

public sealed record GetInvoiceXmlQuery(Guid Id) : IQuery<InvoiceXml>;

public sealed class GetInvoiceXmlHandler(IAppDbContext db, ICurrentUser user, IInvoiceXmlGenerator generator)
    : IQueryHandler<GetInvoiceXmlQuery, InvoiceXml>
{
    public async Task<InvoiceXml> Handle(GetInvoiceXmlQuery q, CancellationToken ct)
    {
        var invoice = await db.Invoices.AsNoTracking().Include(i => i.Customer).Include(i => i.Items)
            .SingleOrDefaultAsync(i => i.Id == q.Id, ct) ?? throw new NotFoundException("Comprobante", q.Id);
        var emisor = await db.Tenants.SingleAsync(t => t.Id == user.TenantId, ct);

        // Nombre de archivo según la convención SUNAT: RUC-TIPO-SERIE-CORRELATIVO.xml
        var fileName = $"{emisor.Ruc}-{(int)invoice.Tipo:D2}-{invoice.Serie}-{invoice.Correlativo}.xml";
        return new InvoiceXml(fileName, generator.Generate(invoice, emisor));
    }
}

public sealed record VoidInvoiceCommand(Guid Id, string Motivo) : ICommand<InvoiceDetailDto>;

public sealed class VoidInvoiceValidator : AbstractValidator<VoidInvoiceCommand>
{
    public VoidInvoiceValidator() => RuleFor(x => x.Motivo).NotEmpty().MaximumLength(250);
}

public sealed class VoidInvoiceHandler(IAppDbContext db) : ICommandHandler<VoidInvoiceCommand, InvoiceDetailDto>
{
    public async Task<InvoiceDetailDto> Handle(VoidInvoiceCommand c, CancellationToken ct)
    {
        var invoice = await db.Invoices.Include(i => i.Customer).Include(i => i.Items)
            .SingleOrDefaultAsync(i => i.Id == c.Id, ct) ?? throw new NotFoundException("Comprobante", c.Id);

        var productIds = invoice.Items.Select(i => i.ProductId).ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        invoice.Anular(c.Motivo, products);
        await db.SaveChangesAsync(ct);
        return invoice.ToDetail();
    }
}
