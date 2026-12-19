using System.ComponentModel.DataAnnotations;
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

    [HttpGet]
    public ActionResult<ListaDeTicketsResponse> Listar(
        [Range(1, int.MaxValue, ErrorMessage = "A página deve ser maior que zero.")] int pagina = 1,
        [Range(1, 100, ErrorMessage = "O tamanho da página deve ser de 1 a 100.")] int tamanhoPagina = 20)
    {
        return Ok(tickets.Listar(pagina, tamanhoPagina));
    }

    [HttpGet("{id:int}")]
    public ActionResult<TicketResponse> Detalhar(int id)
    {
        return Ok(tickets.Detalhar(id));
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult AlterarStatus(int id, AlterarStatusRequest request)
    {
        tickets.AlterarStatus(id, request);

        return NoContent();
    }

    [HttpPost("{id:int}/assumir")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Assumir(int id)
    {
        tickets.Assumir(id);

        return NoContent();
    }

    [HttpPost("{id:int}/comentarios")]
    [ProducesResponseType<ComentarioResponse>(StatusCodes.Status201Created)]
    public ActionResult<ComentarioResponse> Comentar(int id, ComentarRequest request)
    {
        var comentario = tickets.Comentar(id, request);

        // Sem Location, porque nenhuma rota busca um comentário só.
        return StatusCode(StatusCodes.Status201Created, comentario);
    }
}
