using FacturaPro.Application.Abstractions;
using FacturaPro.Application.Exceptions;
using FacturaPro.Application.Messaging;
using FacturaPro.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Application.Features.Products;

public sealed record ProductDto(Guid Id, string Codigo, string Descripcion, decimal ValorUnitario, decimal PrecioConIgv, int Stock);

public sealed record CreateProductCommand(string Codigo, string Descripcion, decimal ValorUnitario, int Stock) : ICommand<ProductDto>;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Codigo).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Descripcion).NotEmpty().MaximumLength(250);
        RuleFor(x => x.ValorUnitario).GreaterThan(0);
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateProductHandler(IAppDbContext db, ICurrentUser user) : ICommandHandler<CreateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(CreateProductCommand c, CancellationToken ct)
    {
        var codigo = c.Codigo.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Codigo == codigo, ct))
            throw new ConflictException($"Ya existe un producto con código {codigo}.");

        var product = new Product(user.TenantId, codigo, c.Descripcion, c.ValorUnitario, c.Stock);
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return product.ToDto();
    }
}

public sealed record ListProductsQuery(string? Search) : IQuery<IReadOnlyList<ProductDto>>;

public sealed class ListProductsHandler(IAppDbContext db) : IQueryHandler<ListProductsQuery, IReadOnlyList<ProductDto>>
{
    public async Task<IReadOnlyList<ProductDto>> Handle(ListProductsQuery q, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Search))
            query = query.Where(p => p.Descripcion.Contains(q.Search) || p.Codigo.Contains(q.Search));
        var list = await query.OrderBy(p => p.Codigo).ToListAsync(ct);
        return list.Select(p => p.ToDto()).ToList();
    }
}

internal static class ProductMapping
{
    public static ProductDto ToDto(this Product p) =>
        new(p.Id, p.Codigo, p.Descripcion, p.ValorUnitario,
            Math.Round(p.ValorUnitario * (1 + Invoice.TasaIgv), 2, MidpointRounding.AwayFromZero), p.Stock);
}
