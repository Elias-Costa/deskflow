using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.IntegrationTests;

public class AlterarStatusTests
{
    [Fact]
    public async Task Fechar_um_chamado_aberto_devolve_204_e_o_detalhe_mostra_fechado()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        var resposta = await cliente.PatchAsJsonAsync("/api/tickets/1/status", new { status = "Fechado" });

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal("Fechado", chamado.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Mudanca_proibida_devolve_422_com_o_motivo_e_nao_muda_o_chamado()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        var resposta = await cliente.PatchAsJsonAsync("/api/tickets/1/status", new { status = "Resolvido" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(422, problema?.Status);
        Assert.Equal("Um chamado aberto só pode ser assumido ou fechado.", problema?.Detail);

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal("Aberto", chamado.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("resolvidoEm").ValueKind);
    }

    [Fact]
    public async Task Numero_inexistente_devolve_404_em_problem_details()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var resposta = await cliente.PatchAsJsonAsync("/api/tickets/99/status", new { status = "Fechado" });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);

        // A mensagem separa o chamado que não existe da rota que não existe, que também devolve 404.
        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Chamado não encontrado.", problema?.Detail);
    }

    [Theory]
    [InlineData("{}", "status", "O status é obrigatório.")]
    [InlineData("""{ "status": null }""", "status", "O status é obrigatório.")]
    [InlineData("""{ "status": "Cancelado" }""", "$.status", "O valor informado não é válido.")]
    public async Task Recusa_status_ausente_nulo_ou_desconhecido(string json, string chave, string mensagem)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        using var corpo = new StringContent(json, Encoding.UTF8, "application/json");

        var resposta = await cliente.PatchAsync("/api/tickets/1/status", corpo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var problema = await resposta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        var erro = Assert.Single(problema!.Errors);
        Assert.Equal(chave, erro.Key);
        Assert.Equal([mensagem], erro.Value);
    }
}
