using DeskFlow.Application.Painel;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.Api.Controllers;

[ApiController]
[Route("api/painel")]
public sealed class PainelController(IPainelConsulta painel) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PainelResponse>> Consultar(CancellationToken cancellationToken)
    {
        return Ok(await painel.ConsultarAsync(cancellationToken));
    }
}
