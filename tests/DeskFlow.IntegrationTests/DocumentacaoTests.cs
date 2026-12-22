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

    // É por aqui que o Scalar sabe em quais rotas enviar o token.
    [Fact]
    public async Task A_descricao_pede_o_token_em_todas_as_rotas_menos_nas_de_acesso()
    {
        var descricao = await LerDescricaoAsync();

        var esquema = descricao.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", esquema.GetProperty("type").GetString());
        Assert.Equal("bearer", esquema.GetProperty("scheme").GetString());

        var rotas = descricao.GetProperty("paths").EnumerateObject().ToList();
        var comToken = rotas.Where(rota => rota.Value.EnumerateObject().All(PedeToken)).Select(rota => rota.Name);
        var semToken = rotas.Where(rota => !rota.Value.EnumerateObject().Any(PedeToken)).Select(rota => rota.Name);

        Assert.Equal(
            [
                "/api/painel",
                "/api/tickets",
                "/api/tickets/{id}",
                "/api/tickets/{id}/assumir",
                "/api/tickets/{id}/comentarios",
                "/api/tickets/{id}/status",
                "/api/usuarios",
                "/api/usuarios/{id}/perfil",
            ],
            comToken.Order(StringComparer.Ordinal));
        Assert.Equal(["/api/auth/login", "/api/auth/registrar"], semToken.Order(StringComparer.Ordinal));
    }

    private static bool PedeToken(JsonProperty operacao) =>
        operacao.Value.TryGetProperty("security", out var seguranca)
            && seguranca.EnumerateArray().Any(exigencia => exigencia.TryGetProperty("Bearer", out _));

    private static async Task<JsonElement> LerDescricaoAsync()
    {
        await using var api = await CriarApiAsync("Development");
        using var cliente = api.CreateClient();

        return await cliente.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
    }

    private static async Task<WebApplicationFactory<Program>> CriarApiAsync(string ambiente) =>
        ApiComBanco.Criar(ambiente, await SqlServerDeTeste.ReservarBancoAsync());
}
