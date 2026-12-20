using System.Text;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Seguranca;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DeskFlow.IntegrationTests;

public class GeradorDeTokenTests
{
    private static readonly DateTimeOffset Agora = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);

    private static readonly JwtOptions Opcoes = new()
    {
        Chave = "chave-do-gerador-com-mais-de-32-caracteres",
        Emissor = "emissor-de-teste",
        Audiencia = "audiencia-de-teste",
    };

    private readonly Usuario usuario =
        Usuario.Criar("Ana Souza", Email.Criar("ana@empresa.com"), "hash-de-exemplo", Perfil.Agente);

    private readonly GeradorDeToken gerador = new(Options.Create(Opcoes), new RelogioDeTeste(Agora));

    [Fact]
    public void O_token_traz_a_pessoa_o_emissor_e_a_audiencia()
    {
        var token = Ler(gerador.Gerar(usuario));

        Assert.Equal(usuario.Id.ToString(), token.Subject);
        Assert.Equal("Ana Souza", token.GetClaim("name").Value);
        Assert.Equal("Agente", token.GetClaim("role").Value);
        Assert.Equal("emissor-de-teste", token.Issuer);
        Assert.Equal(["audiencia-de-teste"], token.Audiences);
    }

    [Fact]
    public void O_token_vale_por_2_horas_contadas_do_relogio_injetado()
    {
        var token = Ler(gerador.Gerar(usuario));

        // O início também é conferido porque a biblioteca o preencheria com o relógio da máquina.
        Assert.Equal(Agora.UtcDateTime, token.IssuedAt);
        Assert.Equal(Agora.UtcDateTime, token.ValidFrom);
        Assert.Equal(Agora.AddHours(2).UtcDateTime, token.ValidTo);
    }

    // O conteúdo do token é assinado, e não cifrado: quem tiver um consegue ler tudo o que está nele (RNF-13).
    [Fact]
    public void O_token_nao_leva_o_email_nem_o_hash_da_senha()
    {
        var token = Ler(gerador.Gerar(usuario));

        var valores = token.Claims.Select(claim => claim.Value).ToList();
        Assert.DoesNotContain(usuario.Email.Valor, valores);
        Assert.DoesNotContain(usuario.SenhaHash, valores);
    }

    [Fact]
    public async Task O_token_e_assinado_em_HS256_com_a_chave_configurada()
    {
        var token = gerador.Gerar(usuario);

        Assert.Equal("HS256", Ler(token).Alg);
        Assert.True(await AssinaturaConfereAsync(token, Opcoes.Chave));
        Assert.False(await AssinaturaConfereAsync(token, "outra-chave-com-mais-de-32-caracteres"));
    }

    private static JsonWebToken Ler(string token) => new JsonWebTokenHandler().ReadJsonWebToken(token);

    private static async Task<bool> AssinaturaConfereAsync(string token, string chave)
    {
        var resultado = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)),

            // Só a assinatura interessa aqui, e o token do relógio de teste já venceu no relógio da máquina.
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false,
        });

        return resultado.IsValid;
    }
}
