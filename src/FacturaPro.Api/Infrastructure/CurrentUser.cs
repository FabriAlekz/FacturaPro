using System.IdentityModel.Tokens.Jwt;
using FacturaPro.Application.Abstractions;
using FacturaPro.Infrastructure.Security;

namespace FacturaPro.Api.Infrastructure;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private System.Security.Claims.ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid TenantId => Guid.TryParse(Principal?.FindFirst(AppClaims.TenantId)?.Value, out var id) ? id : Guid.Empty;

    public Guid UserId => Guid.TryParse(Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id) ? id : Guid.Empty;
}
