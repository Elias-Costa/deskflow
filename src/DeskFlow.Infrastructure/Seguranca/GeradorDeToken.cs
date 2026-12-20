using System.Text;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Usuarios;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DeskFlow.Infrastructure.Seguranca;

public sealed class GeradorDeToken(IOptions<JwtOptions> opcoes, TimeProvider relogio) : IGeradorDeToken
{
    private static readonly TimeSpan Validade = TimeSpan.FromHours(2);

    public string Gerar(Usuario usuario)
    {
        var jwt = opcoes.Value;
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Chave));
        var agora = relogio.GetUtcNow().UtcDateTime;

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Emissor,
            Audience = jwt.Audiencia,

            // As três datas são informadas porque a biblioteca completa a que faltar com o relógio da máquina (RNF-03).
            IssuedAt = agora,
            NotBefore = agora,
            Expires = agora + Validade,

            // Sem o e-mail nem o hash: o conteúdo do token é assinado, e não cifrado, e quem tiver um consegue lê-lo.
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = usuario.Id.ToString(),
                [JwtRegisteredClaimNames.Name] = usuario.Nome,
                ["role"] = usuario.Perfil.ToString(),
            },
            SigningCredentials = new SigningCredentials(chave, SecurityAlgorithms.HmacSha256),
        });
    }
}
