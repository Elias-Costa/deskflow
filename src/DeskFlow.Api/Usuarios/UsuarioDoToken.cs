using System.Security.Claims;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Usuarios;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DeskFlow.Api.Usuarios;

// O token é a única fonte confiável de quem é a pessoa, porque é assinado: o corpo, a rota e um cabeçalho qualquer são
// escritos por quem envia a requisição.
public sealed class UsuarioDoToken(IHttpContextAccessor contextoHttp) : IUsuarioAtual
{
    // Pública porque a policy de atendente confere o mesmo campo do token.
    public const string CampoDoPerfil = "role";

    public Guid Id => Guid.Parse(Ler(JwtRegisteredClaimNames.Sub));

    public string Nome => Ler(JwtRegisteredClaimNames.Name);

    public Perfil Perfil => Enum.Parse<Perfil>(Ler(CampoDoPerfil));

    // Só falta quando uma rota sem [Authorize] pergunta quem é a pessoa, e isso é defeito do código. Um valor vazio no lugar
    // da exceção esconderia o defeito.
    private string Ler(string claim) =>
        contextoHttp.HttpContext?.User.FindFirstValue(claim)
            ?? throw new InvalidOperationException($"A requisição não tem um token com o campo \"{claim}\".");
}
