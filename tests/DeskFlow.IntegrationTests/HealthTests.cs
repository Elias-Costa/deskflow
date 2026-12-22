using System.Net;

namespace DeskFlow.IntegrationTests;

public class HealthTests
{
    // Nada responde na porta 1.
    private const string ConexaoSemBanco =
        "Server=127.0.0.1,1;Database=DeskFlow;Integrated Security=true;Connect Timeout=1";

    [Fact]
    public async Task Sem_token_o_health_responde_200()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = null;

        var resposta = await cliente.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // O /health diz só se a API está no ar (RNF-19), e não se o banco responde.
    [Fact]
    public async Task Sem_banco_o_health_continua_respondendo_200()
    {
        // Fora de Development, porque nele a API procura o banco ao iniciar.
        await using var api = ApiComBanco.Criar("Testes", ConexaoSemBanco);
        using var cliente = api.CreateClient();

        var resposta = await cliente.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }
}
