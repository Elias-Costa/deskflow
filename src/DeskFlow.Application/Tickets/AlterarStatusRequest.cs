using System.ComponentModel.DataAnnotations;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

public sealed record AlterarStatusRequest
{
    // Anulável porque o campo pode faltar no JSON. Sem isso, ele chegaria como zero, e não como falta.
    [Required(ErrorMessage = "O status é obrigatório.")]
    public StatusTicket? Status { get; init; }
}
