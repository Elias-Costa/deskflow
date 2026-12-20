using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Api.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.IntegrationTests;

public class DetalharTicketTests
{
    [Fact]
    public async Task Detalhe_devolve_200_com_todos_os_dados_do_chamado()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        var resposta = await cliente.GetAsync("/api/tickets/1");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var chamado = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        var usuarioFixo = new UsuarioFixo();
        Assert.Equal(1, chamado.GetProperty("id").GetInt32());
        Assert.Equal("Nota fiscal rejeitada", chamado.GetProperty("titulo").GetString());
        Assert.Equal("A venda de sementes não gera a nota.", chamado.GetProperty("descricao").GetString());
        Assert.Equal("Alta", chamado.GetProperty("prioridade").GetString());
        Assert.Equal("Fiscal", chamado.GetProperty("modulo").GetString());
        Assert.Equal("Aberto", chamado.GetProperty("status").GetString());
        Assert.Equal(usuarioFixo.Id, chamado.GetProperty("solicitante").GetProperty("id").GetGuid());
        Assert.Equal(usuarioFixo.Nome, chamado.GetProperty("solicitante").GetProperty("nome").GetString());
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("responsavel").ValueKind);
        Assert.Equal(ApiDeTeste.Agora, chamado.GetProperty("abertoEm").GetDateTimeOffset());
        Assert.Equal(ApiDeTeste.Agora.AddHours(8), chamado.GetProperty("prazo").GetDateTimeOffset());
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("resolvidoEm").ValueKind);
        Assert.False(chamado.GetProperty("atrasado").GetBoolean());
        Assert.Equal(0, chamado.GetProperty("comentarios").GetArrayLength());
    }

    [Fact]
    public async Task O_chamado_fica_atrasado_quando_o_relogio_passa_do_prazo()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        api.Relogio.Avancar(TimeSpan.FromHours(8));
        var noPrazo = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");

        api.Relogio.Avancar(TimeSpan.FromSeconds(1));
        var depoisDoPrazo = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");

        Assert.False(noPrazo.GetProperty("atrasado").GetBoolean());
        Assert.True(depoisDoPrazo.GetProperty("atrasado").GetBoolean());
    }

    [Fact]
    public async Task Numero_inexistente_devolve_404_em_problem_details()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var resposta = await cliente.GetAsync("/api/tickets/99");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(404, problema?.Status);
        Assert.Equal("Chamado não encontrado.", problema?.Detail);
    }
}
