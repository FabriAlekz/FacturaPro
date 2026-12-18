using FacturaPro.Domain.Common;

namespace FacturaPro.Domain.Entities;

/// <summary>Empresa emisora. Cada tenant ve solo sus propios datos.</summary>
public class Tenant : Entity
{
    public string Ruc { get; private set; } = default!;
    public string RazonSocial { get; private set; } = default!;
    public string Direccion { get; private set; } = default!;

    private Tenant() { }

    public Tenant(string ruc, string razonSocial, string direccion)
    {
        if (ruc.Length != 11 || !ruc.All(char.IsDigit))
            throw new DomainException("El RUC debe tener 11 dígitos.");
        Ruc = ruc;
        RazonSocial = razonSocial;
        Direccion = direccion;
    }
}
