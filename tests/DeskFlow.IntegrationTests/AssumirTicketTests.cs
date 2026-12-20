using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Api.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.IntegrationTests;

public class AssumirTicketTests
{
    [Fact]
    public async Task Assumir_um_chamado_aberto_devolve_204_e_o_detalhe_mostra_o_responsavel()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        var resposta = await cliente.PostAsync("/api/tickets/1/assumir", content: null);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        var usuarioFixo = new UsuarioFixo();
        Assert.Equal("EmAtendimento", chamado.GetProperty("status").GetString());
        Assert.Equal(usuarioFixo.Id, chamado.GetProperty("responsavel").GetProperty("id").GetGuid());
        Assert.Equal(usuarioFixo.Nome, chamado.GetProperty("responsavel").GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Assumir_um_chamado_fechado_devolve_422_com_o_motivo_e_nao_muda_o_chamado()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await MudarStatusAsync(cliente, "Fechado");

        var resposta = await cliente.PostAsync("/api/tickets/1/assumir", content: null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Não é possível assumir um chamado resolvido ou fechado.", problema?.Detail);

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal("Fechado", chamado.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("responsavel").ValueKind);
    }

    [Fact]
    public async Task Numero_inexistente_devolve_404_em_problem_details()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var resposta = await cliente.PostAsync("/api/tickets/99/assumir", content: null);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);

        // A mensagem separa o chamado que não existe da rota que não existe, que também devolve 404.
        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Chamado não encontrado.", problema?.Detail);
    }

    [Fact]
    public async Task Resolver_guarda_a_data_e_reabrir_a_apaga_sem_mudar_o_responsavel_nem_o_prazo()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        var assumir = await cliente.PostAsync("/api/tickets/1/assumir", content: null);
        Assert.Equal(HttpStatusCode.NoContent, assumir.StatusCode);

        // O relógio anda para que a data da resolução não se confunda com a da abertura.
        api.Relogio.Avancar(TimeSpan.FromHours(2));
        await MudarStatusAsync(cliente, "Resolvido");
        var resolvido = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");

        api.Relogio.Avancar(TimeSpan.FromHours(1));
        await MudarStatusAsync(cliente, "EmAtendimento");
        var reaberto = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");

        Assert.Equal("Resolvido", resolvido.GetProperty("status").GetString());
        Assert.Equal(ApiDeTeste.Agora.AddHours(2), resolvido.GetProperty("resolvidoEm").GetDateTimeOffset());

        Assert.Equal("EmAtendimento", reaberto.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, reaberto.GetProperty("resolvidoEm").ValueKind);
        Assert.Equal(new UsuarioFixo().Id, reaberto.GetProperty("responsavel").GetProperty("id").GetGuid());
        Assert.Equal(ApiDeTeste.Agora.AddHours(8), reaberto.GetProperty("prazo").GetDateTimeOffset());
    }

    private static async Task MudarStatusAsync(HttpClient cliente, string status)
    {
        var resposta = await cliente.PatchAsJsonAsync("/api/tickets/1/status", new { status });

        // Sem esta conferência, uma mudança recusada só apareceria adiante, como um status inesperado no detalhe.
        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }
}
