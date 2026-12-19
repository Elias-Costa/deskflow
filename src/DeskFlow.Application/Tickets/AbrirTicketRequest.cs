using System.ComponentModel.DataAnnotations;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

// Não tem solicitante de propósito: com ele aqui, qualquer um abriria chamado em nome de outra pessoa (RF-03).
// Tudo é anulável porque o campo pode faltar no JSON. Sem isso, um enum ausente chegaria como zero, e não como falta.
public sealed record AbrirTicketRequest
{
    // Os espaços das pontas saem já na chegada, para que o limite valha para o texto que será guardado.
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(120, MinimumLength = 5, ErrorMessage = "O título deve ter de 5 a 120 caracteres.")]
    public string? Titulo { get; init => field = value?.Trim(); }

    [Required(ErrorMessage = "A descrição é obrigatória.")]
    [StringLength(4000, ErrorMessage = "A descrição deve ter até 4000 caracteres.")]
    public string? Descricao { get; init => field = value?.Trim(); }

    [Required(ErrorMessage = "A prioridade é obrigatória.")]
    public Prioridade? Prioridade { get; init; }

    [Required(ErrorMessage = "O módulo é obrigatório.")]
    public Modulo? Modulo { get; init; }
}
