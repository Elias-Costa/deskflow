using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Painel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.Api.Controllers;

[ApiController]
[Authorize(Policy = Politicas.Atendente)]
[Route("api/painel")]
public sealed class PainelController(PainelService painel) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PainelResponse>> Consultar(CancellationToken cancellationToken)
    {
        return Ok(await painel.ConsultarAsync(cancellationToken));
    }
}
