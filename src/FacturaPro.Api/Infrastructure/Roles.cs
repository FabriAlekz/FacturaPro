namespace FacturaPro.Api.Infrastructure;

/// <summary>Combinaciones de roles para [Authorize(Roles = ...)] (RBAC).</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string AdminOVendedor = "Admin,Vendedor";
    public const string AdminOContador = "Admin,Contador";
}
