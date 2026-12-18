using FacturaPro.Domain.Common;
using FacturaPro.Domain.Enums;

namespace FacturaPro.Domain.Entities;

public class User : Entity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Email { get; private set; } = default!;
    public string NombreCompleto { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public UserRole Role { get; private set; }

    private User() { }

    public User(Guid tenantId, string email, string nombreCompleto, string passwordHash, UserRole role)
    {
        TenantId = tenantId;
        Email = email.Trim().ToLowerInvariant();
        NombreCompleto = nombreCompleto;
        PasswordHash = passwordHash;
        Role = role;
    }
}
