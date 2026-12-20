using System.Net;
using DeskFlow.Application.Painel;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DeskFlow.IntegrationTests;

public class CorsTests
{
    // Diferente da origem de desenvolvimento, para provar que a permitida vem da configuração, e não do código.
    private const string OrigemConfigurada = "https://chamados.exemplo.com";

    private const string OrigemDeDesenvolvimento = "http://localhost:5173";

    private const string OrigemLiberada = "Access-Control-Allow-Origin";

    [Fact]
    public async Task A_requisicao_previa_da_origem_configurada_passa_sem_token()
    {
        await using var api = await CriarApiAsync();

        var resposta = await EnviarRequisicaoPreviaAsync(api, OrigemConfigurada);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal([OrigemConfigurada], resposta.Headers.GetValues(OrigemLiberada));
        Assert.Contains("PATCH", LerLista(resposta, "Access-Control-Allow-Methods"));

        var cabecalhos = LerLista(resposta, "Access-Control-Allow-Headers");
        Assert.Contains("authorization", cabecalhos, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("content-type", cabecalhos, StringComparer.OrdinalIgnoreCase);
    }

    // Protocolo e porta também fazem parte da origem: mudar só um deles já é outra.
    [Theory]
    [InlineData("https://outro.exemplo.com")]
    [InlineData("http://chamados.exemplo.com")]
    [InlineData("https://chamados.exemplo.com:8080")]
    public async Task A_requisicao_previa_de_outra_origem_nao_recebe_a_liberacao(string origem)
    {
        await using var api = await CriarApiAsync();

        var resposta = await EnviarRequisicaoPreviaAsync(api, origem);

        Assert.False(resposta.Headers.Contains(OrigemLiberada));
    }

    [Fact]
    public async Task Sem_origem_configurada_nenhuma_e_liberada()
    {
        await using var api = await ApiDeTeste.CriarAsync();

        var resposta = await EnviarRequisicaoPreviaAsync(api, OrigemDeDesenvolvimento);

        Assert.False(resposta.Headers.Contains(OrigemLiberada));
    }

    [Fact]
    public async Task Em_desenvolvimento_a_origem_do_front_e_liberada()
    {
        await using var api = ApiComBanco.Criar("Development", await SqlServerDeTeste.ReservarBancoAsync());

        var resposta = await EnviarRequisicaoPreviaAsync(api, OrigemDeDesenvolvimento);

        Assert.Equal([OrigemDeDesenvolvimento], resposta.Headers.GetValues(OrigemLiberada));
    }

    // Sem o cabeçalho, o navegador esconde a resposta, e a tela não saberia que precisa voltar ao login (RF-02).
    [Fact]
    public async Task O_401_leva_o_cabecalho_de_liberacao()
    {
        await using var api = await CriarApiAsync();
        using var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = null;
        cliente.DefaultRequestHeaders.Add("Origin", OrigemConfigurada);

        var resposta = await cliente.GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal([OrigemConfigurada], resposta.Headers.GetValues(OrigemLiberada));
    }

    [Fact]
    public async Task O_500_leva_o_cabecalho_de_liberacao()
    {
        await using var api = (await CriarApiAsync()).WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<IPainelConsulta, PainelQuebrado>()));
        using var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Add("Origin", OrigemConfigurada);

        var resposta = await cliente.GetAsync("/api/painel");

        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
        Assert.Equal([OrigemConfigurada], resposta.Headers.GetValues(OrigemLiberada));
    }

    private static async Task<WebApplicationFactory<Program>> CriarApiAsync() =>
        (await ApiDeTeste.CriarAsync()).WithWebHostBuilder(builder =>
            builder.UseSetting("Cors:Origens:0", OrigemConfigurada));

    // A pergunta que o navegador faz sozinho antes de um PATCH para outra origem. Ele nunca envia o token nela.
    private static async Task<HttpResponseMessage> EnviarRequisicaoPreviaAsync(
        WebApplicationFactory<Program> api, string origem)
    {
        using var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = null;

        using var requisicao = new HttpRequestMessage(HttpMethod.Options, "/api/tickets/1/status");
        requisicao.Headers.Add("Origin", origem);
        requisicao.Headers.Add("Access-Control-Request-Method", "PATCH");
        requisicao.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        return await cliente.SendAsync(requisicao);
    }

    // O cabeçalho pode vir numa linha só, com os valores separados por vírgula.
    private static string[] LerLista(HttpResponseMessage resposta, string cabecalho) =>
        [.. resposta.Headers.GetValues(cabecalho)
            .SelectMany(valor => valor.Split(',', StringSplitOptions.TrimEntries))];
}
