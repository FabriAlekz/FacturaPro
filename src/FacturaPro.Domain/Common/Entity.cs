namespace FacturaPro.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}

/// <summary>Entidad que pertenece a una empresa (tenant). Se aísla con filtros de EF Core y Row-Level Security.</summary>
public interface ITenantEntity
{
    Guid TenantId { get; }
}
