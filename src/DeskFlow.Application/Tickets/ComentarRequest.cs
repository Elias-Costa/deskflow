using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Application.Tickets;

// Não tem autor de propósito: com ele aqui, qualquer um comentaria em nome de outra pessoa.
public sealed record ComentarRequest
{
    // Anulável porque o campo pode faltar no JSON.
    // Os espaços das pontas saem já na chegada, para que o limite valha para o texto que será guardado.
    [Required(ErrorMessage = "O comentário é obrigatório.")]
    [StringLength(2000, ErrorMessage = "O comentário deve ter até 2000 caracteres.")]
    public string? Texto { get; init => field = value?.Trim(); }
}
