using DeskFlow.Application.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<AcessoResponse>> Entrar(EntrarRequest request, CancellationToken cancellationToken)
    {
        return Ok(await auth.EntrarAsync(request, cancellationToken));
    }
}
