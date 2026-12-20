using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Usuarios;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DeskFlow.IntegrationTests;

public class JwtOptionsTests
{
    private const string ChaveDe31Caracteres = "chave-de-teste-com-31-caractere";
    private const string ChaveDe32Caracteres = "chave-de-teste-com-32-caracteres";

    [Fact]
    public async Task Sem_chave_a_api_nao_inicia()
    {
        await using var api = CriarApi(chave: null);

        var erro = Assert.Throws<OptionsValidationException>(() => api.CreateClient());

        Assert.Contains("Jwt:Chave", erro.Message);
    }

    [Fact]
    public async Task Com_chave_de_31_caracteres_a_api_nao_inicia_e_o_erro_nao_mostra_a_chave()
    {
        await using var api = CriarApi(ChaveDe31Caracteres);

        var erro = Assert.Throws<OptionsValidationException>(() => api.CreateClient());

        Assert.Contains("Jwt:Chave", erro.Message);

        // No ToString, que é o que aparece no terminal, porque ele inclui também as exceções internas.
        Assert.DoesNotContain(ChaveDe31Caracteres, erro.ToString());
    }

    [Fact]
    public async Task Com_chave_de_32_caracteres_a_api_inicia_e_gera_o_token()
    {
        await using var api = CriarApi(ChaveDe32Caracteres);
        using var cliente = api.CreateClient();

        var gerador = api.Services.GetRequiredService<IGeradorDeToken>();
        var token = new JsonWebTokenHandler().ReadJsonWebToken(
            gerador.Gerar(Usuario.Criar("Ana Souza", Email.Criar("ana@empresa.com"), "hash-de-exemplo", Perfil.Agente)));

        Assert.Equal("deskflow-api", token.Issuer);
        Assert.Equal(["deskflow-web"], token.Audiences);
    }

    [Theory]
    [InlineData("Jwt:Emissor")]
    [InlineData("Jwt:Audiencia")]
    public async Task Sem_emissor_ou_sem_audiencia_a_api_nao_inicia(string configuracao)
    {
        await using var api = CriarApi(ChaveDe32Caracteres)
            .WithWebHostBuilder(builder => builder.UseSetting(configuracao, ""));

        var erro = Assert.Throws<OptionsValidationException>(() => api.CreateClient());

        Assert.Contains(configuracao, erro.Message);
    }

    [Fact]
    public async Task Sem_chave_em_desenvolvimento_a_api_para_antes_de_criar_o_banco()
    {
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();

        // Vazia, e não ausente, porque em Development a API lê os user-secrets de quem roda o teste.
        await using var api = ApiComBanco.Criar("Development", conexao)
            .WithWebHostBuilder(builder => builder.UseSetting("Jwt:Chave", ""));

        Assert.Throws<OptionsValidationException>(() => api.CreateClient());
        Assert.False(await SqlServerDeTeste.BancoExisteAsync(conexao));
    }

    // Sem banco, porque fora de Development a API só o procura quando chega uma requisição.
    private static WebApplicationFactory<Program> CriarApi(string? chave) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testes");

            if (chave is not null)
            {
                builder.UseSetting("Jwt:Chave", chave);
            }
        });
}
