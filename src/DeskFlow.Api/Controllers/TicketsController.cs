using DeskFlow.Application.Tickets;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.Api.Controllers;

[ApiController]
[Route("api/tickets")]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<TicketResponse>(StatusCodes.Status201Created)]
    public ActionResult<TicketResponse> Abrir(AbrirTicketRequest request)
    {
        var ticket = tickets.Abrir(request);

        return StatusCode(StatusCodes.Status201Created, ticket);
    }
}
