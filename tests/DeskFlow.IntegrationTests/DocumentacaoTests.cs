using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DeskFlow.IntegrationTests;

public class DocumentacaoTests
{
    [Theory]
    [InlineData("/scalar/v1")]
    [InlineData("/openapi/v1.json")]
    public async Task Em_desenvolvimento_a_documentacao_responde_200(string rota)
    {
        await using var api = await CriarApiAsync("Development");
        using var cliente = api.CreateClient();

        var resposta = await cliente.GetAsync(rota);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Theory]
    [InlineData("/scalar/v1")]
    [InlineData("/openapi/v1.json")]
    public async Task Em_producao_a_documentacao_responde_404(string rota)
    {
        await using var api = await CriarApiAsync("Production");
        using var cliente = api.CreateClient();

        var resposta = await cliente.GetAsync(rota);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Theory]
    [InlineData("Prioridade")]
    [InlineData("Modulo")]
    [InlineData("StatusTicket")]
    [InlineData("Perfil")]
    public async Task A_descricao_nao_mostra_enum_como_numero(string nomeDoEnum)
    {
        var descricao = await LerDescricaoAsync();

        var esquema = descricao.GetProperty("components").GetProperty("schemas").GetProperty(nomeDoEnum);

        // Procura no texto, e não só em "type", porque ele pode ser um valor ou uma lista, como ["integer", "null"].
        Assert.DoesNotContain("integer", esquema.GetRawText());
    }

    [Fact]
    public async Task A_descricao_de_abrir_chamado_mostra_o_201()
    {
        var descricao = await LerDescricaoAsync();

        var respostas = descricao
            .GetProperty("paths").GetProperty("/api/tickets").GetProperty("post").GetProperty("responses");

        Assert.True(respostas.TryGetProperty("201", out _));
        Assert.False(respostas.TryGetProperty("200", out _));
    }

    private static async Task<JsonElement> LerDescricaoAsync()
    {
        await using var api = await CriarApiAsync("Development");
        using var cliente = api.CreateClient();

        return await cliente.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
    }

    private static async Task<WebApplicationFactory<Program>> CriarApiAsync(string ambiente) =>
        ApiComBanco.Criar(ambiente, await SqlServerDeTeste.ReservarBancoAsync());
}
