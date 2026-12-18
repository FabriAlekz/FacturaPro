using FacturaPro.Application.Abstractions;
using FacturaPro.Application.Exceptions;
using FacturaPro.Application.Messaging;
using FacturaPro.Domain.Entities;
using FacturaPro.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Application.Features.Customers;

public sealed record CustomerDto(Guid Id, string TipoDocumento, string NumeroDocumento, string RazonSocial, string? Email);

public sealed record CreateCustomerCommand(TipoDocumentoIdentidad TipoDocumento, string NumeroDocumento, string RazonSocial, string? Email)
    : ICommand<CustomerDto>;

public sealed class CreateCustomerValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerValidator()
    {
        RuleFor(x => x.TipoDocumento).IsInEnum();
        RuleFor(x => x.NumeroDocumento).NotEmpty().Matches("^[0-9]+$")
            .Length(11).When(x => x.TipoDocumento == TipoDocumentoIdentidad.RUC)
            .Length(8).When(x => x.TipoDocumento == TipoDocumentoIdentidad.DNI);
        RuleFor(x => x.RazonSocial).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class CreateCustomerHandler(IAppDbContext db, ICurrentUser user) : ICommandHandler<CreateCustomerCommand, CustomerDto>
{
    public async Task<CustomerDto> Handle(CreateCustomerCommand c, CancellationToken ct)
    {
        if (await db.Customers.AnyAsync(x => x.NumeroDocumento == c.NumeroDocumento, ct))
            throw new ConflictException($"Ya existe un cliente con documento {c.NumeroDocumento}.");

        var customer = new Customer(user.TenantId, c.TipoDocumento, c.NumeroDocumento, c.RazonSocial, c.Email);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return customer.ToDto();
    }
}

public sealed record ListCustomersQuery(string? Search) : IQuery<IReadOnlyList<CustomerDto>>;

public sealed class ListCustomersHandler(IAppDbContext db) : IQueryHandler<ListCustomersQuery, IReadOnlyList<CustomerDto>>
{
    public async Task<IReadOnlyList<CustomerDto>> Handle(ListCustomersQuery q, CancellationToken ct)
    {
        var query = db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Search))
            query = query.Where(c => c.RazonSocial.Contains(q.Search) || c.NumeroDocumento.Contains(q.Search));
        var list = await query.OrderBy(c => c.RazonSocial).ToListAsync(ct);
        return list.Select(c => c.ToDto()).ToList();
    }
}

internal static class CustomerMapping
{
    public static CustomerDto ToDto(this Customer c) =>
        new(c.Id, c.TipoDocumento.ToString(), c.NumeroDocumento, c.RazonSocial, c.Email);
}
