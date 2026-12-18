using FacturaPro.Application.Features.Auth;
using FacturaPro.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FacturaPro.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(ISender sender) : ControllerBase
{
    /// <summary>Devuelve un token JWT con el tenant y el rol del usuario.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public Task<LoginResult> Login(LoginCommand command, CancellationToken ct) => sender.Send(command, ct);
}
