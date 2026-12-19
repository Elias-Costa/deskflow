using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Api.Usuarios;

namespace DeskFlow.IntegrationTests;

public class AbrirTicketTests
{
    // Os testes leem o JSON cru, e não o DTO, porque os nomes dos campos e dos enums fazem parte do contrato.
    private static readonly object Pedido = new
    {
        titulo = "Nota fiscal rejeitada",
        descricao = "A venda de sementes não gera a nota.",
        prioridade = "Alta",
        modulo = "Fiscal",
    };

    [Fact]
    public async Task Abrir_devolve_201_com_o_chamado_aberto_e_sem_responsavel()
    {
        await using var api = new ApiDeTeste();
        using var cliente = api.CreateClient();

        var resposta = await cliente.PostAsJsonAsync("/api/tickets", Pedido);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var chamado = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Nota fiscal rejeitada", chamado.GetProperty("titulo").GetString());
        Assert.Equal("A venda de sementes não gera a nota.", chamado.GetProperty("descricao").GetString());
        Assert.Equal("Alta", chamado.GetProperty("prioridade").GetString());
        Assert.Equal("Fiscal", chamado.GetProperty("modulo").GetString());
        Assert.Equal("Aberto", chamado.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("responsavel").ValueKind);
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("resolvidoEm").ValueKind);
        Assert.False(chamado.GetProperty("atrasado").GetBoolean());
    }

    [Fact]
    public async Task O_solicitante_e_o_usuario_atual()
    {
        await using var api = new ApiDeTeste();
        using var cliente = api.CreateClient();

        var chamado = await AbrirAsync(cliente, Pedido);

        var usuarioFixo = new UsuarioFixo();
        var solicitante = chamado.GetProperty("solicitante");
        Assert.Equal(usuarioFixo.Id, solicitante.GetProperty("id").GetGuid());
        Assert.Equal(usuarioFixo.Nome, solicitante.GetProperty("nome").GetString());
    }

    [Fact]
    public async Task O_prazo_conta_a_partir_do_relogio_injetado()
    {
        await using var api = new ApiDeTeste();
        using var cliente = api.CreateClient();

        var chamado = await AbrirAsync(cliente, Pedido);

        Assert.Equal(ApiDeTeste.Agora, chamado.GetProperty("abertoEm").GetDateTimeOffset());
        Assert.Equal(ApiDeTeste.Agora.AddHours(8), chamado.GetProperty("prazo").GetDateTimeOffset());
    }

    [Fact]
    public async Task Ignora_o_solicitante_enviado_no_corpo()
    {
        await using var api = new ApiDeTeste();
        using var cliente = api.CreateClient();
        var outraPessoa = Guid.NewGuid();

        var chamado = await AbrirAsync(cliente, new
        {
            titulo = "Nota fiscal rejeitada",
            descricao = "A venda de sementes não gera a nota.",
            prioridade = "Alta",
            modulo = "Fiscal",
            solicitanteId = outraPessoa,
            solicitante = new { id = outraPessoa, nome = "Outra pessoa" },
        });

        Assert.Equal(new UsuarioFixo().Id, chamado.GetProperty("solicitante").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Os_numeros_sao_sequenciais_a_partir_de_1()
    {
        await using var api = new ApiDeTeste();
        using var cliente = api.CreateClient();

        var primeiro = await AbrirAsync(cliente, Pedido);
        var segundo = await AbrirAsync(cliente, Pedido);

        Assert.Equal(1, primeiro.GetProperty("id").GetInt32());
        Assert.Equal(2, segundo.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task Chamados_abertos_ao_mesmo_tempo_nunca_recebem_o_mesmo_numero()
    {
        const int quantidade = 200;
        await using var api = new ApiDeTeste();
        using var cliente = api.CreateClient();

        var chamados = await Task.WhenAll(
            Enumerable.Range(0, quantidade).Select(_ => AbrirAsync(cliente, Pedido)));

        var numeros = chamados.Select(chamado => chamado.GetProperty("id").GetInt32()).Order();
        Assert.Equal(Enumerable.Range(1, quantidade), numeros);
    }

    private static async Task<JsonElement> AbrirAsync(HttpClient cliente, object pedido)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/tickets", pedido);

        // Sem esta conferência, um erro da API apareceria como campo ausente no JSON, e não como a falha que é.
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }
}
