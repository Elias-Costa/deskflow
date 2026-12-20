using DeskFlow.Application.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("registrar")]
    [AllowAnonymous]
    public async Task<ActionResult<AcessoResponse>> Cadastrar(
        CadastrarRequest request, CancellationToken cancellationToken)
    {
        return Ok(await auth.CadastrarAsync(request, cancellationToken));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AcessoResponse>> Entrar(EntrarRequest request, CancellationToken cancellationToken)
    {
        return Ok(await auth.EntrarAsync(request, cancellationToken));
    }
}
