using FacturaPro.Domain.Common;

namespace FacturaPro.Domain.Entities;

public class Product : Entity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Codigo { get; private set; } = default!;
    public string Descripcion { get; private set; } = default!;
    /// <summary>Valor unitario sin IGV.</summary>
    public decimal ValorUnitario { get; private set; }
    public int Stock { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private Product() { }

    public Product(Guid tenantId, string codigo, string descripcion, decimal valorUnitario, int stock)
    {
        if (valorUnitario <= 0) throw new DomainException("El valor unitario debe ser mayor a cero.");
        if (stock < 0) throw new DomainException("El stock no puede ser negativo.");
        TenantId = tenantId;
        Codigo = codigo.Trim().ToUpperInvariant();
        Descripcion = descripcion;
        ValorUnitario = valorUnitario;
        Stock = stock;
    }

    public void DescontarStock(int cantidad)
    {
        if (cantidad <= 0) throw new DomainException("La cantidad debe ser mayor a cero.");
        if (cantidad > Stock)
            throw new DomainException($"Stock insuficiente para {Codigo}: disponible {Stock}, solicitado {cantidad}.");
        Stock -= cantidad;
    }

    public void ReponerStock(int cantidad) => Stock += cantidad;
}
