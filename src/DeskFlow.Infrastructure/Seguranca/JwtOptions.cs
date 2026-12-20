using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Infrastructure.Seguranca;

// As mensagens dizem onde corrigir, e nunca o valor recebido, porque elas aparecem no terminal e no log (RNF-13).
public sealed class JwtOptions
{
    private const string ChaveInvalida =
        "Configure Jwt:Chave com pelo menos 32 caracteres, nos user-secrets ou na variável de ambiente Jwt__Chave.";

    // O HS256 pede uma chave de pelo menos 256 bits, que são 32 caracteres de um byte (RNF-14).
    [Required(ErrorMessage = ChaveInvalida)]
    [MinLength(32, ErrorMessage = ChaveInvalida)]
    public string Chave { get; init; } = "";

    [Required(ErrorMessage = "Configure Jwt:Emissor no appsettings.json.")]
    public string Emissor { get; init; } = "";

    [Required(ErrorMessage = "Configure Jwt:Audiencia no appsettings.json.")]
    public string Audiencia { get; init; } = "";
}
