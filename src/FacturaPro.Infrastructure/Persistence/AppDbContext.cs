using FacturaPro.Application.Abstractions;
using FacturaPro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : DbContext(options), IAppDbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    /// <summary>Tenant de la petición; EF Core lo evalúa en cada consulta.</summary>
    private Guid CurrentTenantId => currentUser.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Primera capa de aislamiento multi-tenant: filtros globales de EF Core.
        // La segunda capa es Row-Level Security en SQL Server (ver migración AddRowLevelSecurity).
        modelBuilder.Entity<User>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<Customer>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<Product>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<Invoice>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
    }
}
