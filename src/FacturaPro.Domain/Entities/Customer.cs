using FacturaPro.Domain.Common;
using FacturaPro.Domain.Enums;

namespace FacturaPro.Domain.Entities;

public class Customer : Entity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public TipoDocumentoIdentidad TipoDocumento { get; private set; }
    public string NumeroDocumento { get; private set; } = default!;
    public string RazonSocial { get; private set; } = default!;
    public string? Email { get; private set; }

    private Customer() { }

    public Customer(Guid tenantId, TipoDocumentoIdentidad tipo, string numeroDocumento, string razonSocial, string? email)
    {
        var longitud = tipo == TipoDocumentoIdentidad.RUC ? 11 : 8;
        if (numeroDocumento.Length != longitud || !numeroDocumento.All(char.IsDigit))
            throw new DomainException($"El {tipo} debe tener {longitud} dígitos.");

        TenantId = tenantId;
        TipoDocumento = tipo;
        NumeroDocumento = numeroDocumento;
        RazonSocial = razonSocial;
        Email = email;
    }
}
