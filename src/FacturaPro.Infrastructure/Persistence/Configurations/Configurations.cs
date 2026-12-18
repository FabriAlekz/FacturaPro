using FacturaPro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FacturaPro.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> b)
    {
        b.Property(x => x.Ruc).HasMaxLength(11).IsFixedLength();
        b.Property(x => x.RazonSocial).HasMaxLength(200);
        b.Property(x => x.Direccion).HasMaxLength(250);
        b.HasIndex(x => x.Ruc).IsUnique();
    }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.Property(x => x.Email).HasMaxLength(150);
        b.Property(x => x.NombreCompleto).HasMaxLength(150);
        b.Property(x => x.PasswordHash).HasMaxLength(100);
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(x => x.Email).IsUnique();
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.Property(x => x.NumeroDocumento).HasMaxLength(11);
        b.Property(x => x.RazonSocial).HasMaxLength(200);
        b.Property(x => x.Email).HasMaxLength(150);
        b.HasIndex(x => new { x.TenantId, x.NumeroDocumento }).IsUnique();
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.Property(x => x.Codigo).HasMaxLength(30);
        b.Property(x => x.Descripcion).HasMaxLength(250);
        b.Property(x => x.ValorUnitario).HasPrecision(12, 2);
        b.Property(x => x.RowVersion).IsRowVersion(); // concurrencia optimista sobre el stock
        b.HasIndex(x => new { x.TenantId, x.Codigo }).IsUnique();
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.Property(x => x.Serie).HasMaxLength(4).IsFixedLength();
        b.Property(x => x.Tipo).HasConversion<int>();
        b.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.MotivoAnulacion).HasMaxLength(250);
        b.Property(x => x.OperacionGravada).HasPrecision(14, 2);
        b.Property(x => x.Igv).HasPrecision(14, 2);
        b.Property(x => x.Total).HasPrecision(14, 2);
        b.Ignore(x => x.Numero);
        b.HasIndex(x => new { x.TenantId, x.Serie, x.Correlativo }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.FechaEmision });
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class InvoiceItemConfiguration : IEntityTypeConfiguration<InvoiceItem>
{
    public void Configure(EntityTypeBuilder<InvoiceItem> b)
    {
        b.Property(x => x.Codigo).HasMaxLength(30);
        b.Property(x => x.Descripcion).HasMaxLength(250);
        b.Property(x => x.ValorUnitario).HasPrecision(12, 2);
        b.Property(x => x.ValorVenta).HasPrecision(14, 2);
        b.Property(x => x.Igv).HasPrecision(14, 2);
        b.Property(x => x.PrecioVenta).HasPrecision(14, 2);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
