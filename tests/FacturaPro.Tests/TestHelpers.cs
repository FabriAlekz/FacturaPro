using FacturaPro.Application.Abstractions;
using FacturaPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Tests;

internal sealed class FakeCurrentUser(Guid tenantId) : ICurrentUser
{
    public Guid TenantId { get; set; } = tenantId;
    public Guid UserId { get; } = Guid.NewGuid();
    public bool IsAuthenticated => true;
}

internal sealed class FixedClock(DateTime now) : IClock
{
    public DateTime Now { get; } = now;
}

internal static class TestDb
{
    public static AppDbContext Create(ICurrentUser user, string? name = null) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString()).Options, user);
}
