using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.Api.Controllers;

[ApiController]
[Authorize(Policy = Politicas.Admin)]
[Route("api/usuarios")]
public sealed class UsuariosController(UsuarioService usuarios) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UsuarioResponse>>> Listar(CancellationToken cancellationToken)
    {
        return Ok(await usuarios.ListarAsync(cancellationToken));
    }

    [HttpPatch("{id:guid}/perfil")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AlterarPerfil(
        Guid id, AlterarPerfilRequest request, CancellationToken cancellationToken)
    {
        await usuarios.AlterarPerfilAsync(id, request, cancellationToken);

        return NoContent();
    }
}
