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

        return CreatedAtAction(nameof(Detalhar), new { id = ticket.Id }, ticket);
    }

    [HttpGet("{id:int}")]
    public ActionResult<TicketResponse> Detalhar(int id)
    {
        return Ok(tickets.Detalhar(id));
    }
}
