using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Application.Usuarios;

// Classe, e não record: o ToString de um record mostra todos os campos, e o ASP.NET Core o escreve no log quando o nível é
// Trace. A senha apareceria lá (RNF-13).
public sealed class EntrarRequest
{
    // Os dois são anuláveis porque o campo pode faltar no JSON.
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    public string? Email { get; init; }

    // Só a falta é recusada aqui. Uma senha curta, vazia ou só com espaços é conferida como foi digitada, e o limite de
    // tamanho é assunto do cadastro.
    [Required(AllowEmptyStrings = true, ErrorMessage = "A senha é obrigatória.")]
    public string? Senha { get; init; }
}
