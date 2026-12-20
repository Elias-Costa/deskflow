using DeskFlow.Application.Painel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/painel")]
public sealed class PainelController(IPainelConsulta painel) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PainelResponse>> Consultar(CancellationToken cancellationToken)
    {
        return Ok(await painel.ConsultarAsync(cancellationToken));
    }
}
