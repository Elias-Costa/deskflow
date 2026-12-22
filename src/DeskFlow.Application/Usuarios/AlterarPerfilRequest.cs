using System.ComponentModel.DataAnnotations;
using DeskFlow.Domain.Usuarios;

namespace DeskFlow.Application.Usuarios;

public sealed record AlterarPerfilRequest
{
    // Anulável porque o campo pode faltar no JSON. Sem isso, ele chegaria como zero, e não como falta.
    [Required(ErrorMessage = "O perfil é obrigatório.")]
    public Perfil? Perfil { get; init; }
}
