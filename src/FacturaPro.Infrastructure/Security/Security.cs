using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FacturaPro.Application.Abstractions;
using FacturaPro.Domain.Enums;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FacturaPro.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; init; } = "FacturaPro";
    public string Audience { get; init; } = "FacturaPro.Web";
    public string Key { get; init; } = default!;
    public int ExpirationMinutes { get; init; } = 120;
}

public static class AppClaims
{
    public const string TenantId = "tenant_id";
}

public sealed class JwtTokenGenerator(IOptions<JwtOptions> options) : IJwtTokenGenerator
{
    public string Generate(Guid userId, Guid tenantId, string email, UserRole role)
    {
        var o = options.Value;
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(AppClaims.TenantId, tenantId.ToString()),
            new Claim(ClaimTypes.Role, role.ToString()),
        };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(o.Issuer, o.Audience, claims,
            expires: DateTime.UtcNow.AddMinutes(o.ExpirationMinutes), signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public sealed class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);
    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}

public sealed class SystemClock : IClock
{
    // Hora de Lima (UTC-5, sin horario de verano).
    public DateTime Now => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);
}
