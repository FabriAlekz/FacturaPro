using FacturaPro.Application.Abstractions;
using FacturaPro.Application.Exceptions;
using FacturaPro.Application.Messaging;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Application.Features.Auth;

public sealed record LoginCommand(string Email, string Password) : ICommand<LoginResult>;

public sealed record LoginResult(string Token, string NombreCompleto, string Role, string Empresa);

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginHandler(IAppDbContext db, IPasswordHasher hasher, IJwtTokenGenerator jwt)
    : ICommandHandler<LoginCommand, LoginResult>
{
    public async Task<LoginResult> Handle(LoginCommand command, CancellationToken ct)
    {
        var email = command.Email.Trim().ToLowerInvariant();
        // El login ocurre antes de conocer el tenant: se ignoran los filtros multi-tenant.
        var user = await db.Users.IgnoreQueryFilters().SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !hasher.Verify(command.Password, user.PasswordHash))
            throw new UnauthorizedException("Credenciales inválidas.");

        var tenant = await db.Tenants.SingleAsync(t => t.Id == user.TenantId, ct);
        var token = jwt.Generate(user.Id, user.TenantId, user.Email, user.Role);
        return new LoginResult(token, user.NombreCompleto, user.Role.ToString(), tenant.RazonSocial);
    }
}
