using FacturaPro.Domain.Entities;
using FacturaPro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<User> Users { get; }
    DbSet<Customer> Customers { get; }
    DbSet<Product> Products { get; }
    DbSet<Invoice> Invoices { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Empresa y usuario de la petición actual (se obtienen del token JWT).</summary>
public interface ICurrentUser
{
    Guid TenantId { get; }
    Guid UserId { get; }
    bool IsAuthenticated { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenGenerator
{
    string Generate(Guid userId, Guid tenantId, string email, UserRole role);
}

/// <summary>Genera el XML UBL 2.1 del comprobante.</summary>
public interface IInvoiceXmlGenerator
{
    string Generate(Invoice invoice, Tenant emisor);
}

public interface IClock
{
    DateTime Now { get; }
}
