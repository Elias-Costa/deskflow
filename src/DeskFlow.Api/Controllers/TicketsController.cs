using System.ComponentModel.DataAnnotations;
using DeskFlow.Api.ModelBinding;
using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Tickets;
using DeskFlow.Domain.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tickets")]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<TicketResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TicketResponse>> Abrir(
        AbrirTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await tickets.AbrirAsync(request, cancellationToken);

        return CreatedAtAction(nameof(Detalhar), new { id = ticket.Id }, ticket);
    }

    [HttpGet]
    public async Task<ActionResult<ListaDeTicketsResponse>> Listar(
        [ModelBinder<EnumPeloNomeModelBinder<StatusTicket>>] StatusTicket? status = null,
        [ModelBinder<EnumPeloNomeModelBinder<Prioridade>>] Prioridade? prioridade = null,
        [ModelBinder<EnumPeloNomeModelBinder<Modulo>>] Modulo? modulo = null,
        [StringLength(120, ErrorMessage = "A busca deve ter até 120 caracteres.")] string? busca = null,
        bool? somenteAtrasados = null,
        [Range(1, int.MaxValue, ErrorMessage = "A página deve ser maior que zero.")] int pagina = 1,
        [Range(1, 100, ErrorMessage = "O tamanho da página deve ser de 1 a 100.")] int tamanhoPagina = 20,
        CancellationToken cancellationToken = default)
    {
        // Anulável só para que "?somenteAtrasados=", sem valor, não filtre, como os outros filtros. Com bool, seria 400.
        return Ok(await tickets.ListarAsync(
            status, prioridade, modulo, busca, somenteAtrasados ?? false, pagina, tamanhoPagina, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketResponse>> Detalhar(int id, CancellationToken cancellationToken)
    {
        return Ok(await tickets.DetalharAsync(id, cancellationToken));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = Politicas.Atendente)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AlterarStatus(
        int id, AlterarStatusRequest request, CancellationToken cancellationToken)
    {
        await tickets.AlterarStatusAsync(id, request, cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:int}/assumir")]
    [Authorize(Policy = Politicas.Atendente)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Assumir(int id, CancellationToken cancellationToken)
    {
        await tickets.AssumirAsync(id, cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:int}/comentarios")]
    [ProducesResponseType<ComentarioResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ComentarioResponse>> Comentar(
        int id, ComentarRequest request, CancellationToken cancellationToken)
    {
        var comentario = await tickets.ComentarAsync(id, request, cancellationToken);

        // Sem Location, porque nenhuma rota busca um comentário só.
        return StatusCode(StatusCodes.Status201Created, comentario);
    }
}
