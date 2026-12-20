using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Application.Usuarios;

// Não tem perfil de propósito: com ele aqui, qualquer um se cadastraria como Admin (RN-09).
// Classe, e não record: o ToString de um record mostra todos os campos, e o ASP.NET Core o escreve no log quando o nível é
// Trace. A senha apareceria lá (RNF-13).
public sealed class CadastrarRequest
{
    // Os três são anuláveis porque o campo pode faltar no JSON.
    // No nome e no e-mail, os espaços das pontas saem já na chegada, para que o limite valha para o texto que será guardado.
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(100, ErrorMessage = "O nome deve ter até 100 caracteres.")]
    public string? Nome { get; init => field = value?.Trim(); }

    // O tipo vai com o nome inteiro porque, dentro desta classe, Email é a propriedade, e não o objeto de valor.
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [StringLength(DeskFlow.Domain.Usuarios.Email.TamanhoMaximo, ErrorMessage = "O e-mail deve ter até 200 caracteres.")]
    [EmailValido(ErrorMessage = "O e-mail informado não é válido.")]
    public string? Email { get; init => field = value?.Trim(); }

    // Sem o Trim dos outros dois: um espaço na senha pode ser intencional, e tirá-lo mudaria em silêncio o que a pessoa
    // escolheu. Pelo mesmo motivo, uma só com espaços não conta como falta, e quem a julga é o tamanho.
    [Required(AllowEmptyStrings = true, ErrorMessage = "A senha é obrigatória.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter de 8 a 100 caracteres.")]
    public string? Senha { get; init; }
}
