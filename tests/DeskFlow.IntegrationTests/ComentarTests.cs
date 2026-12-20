using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DeskFlow.Api.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.IntegrationTests;

public class ComentarTests
{
    [Fact]
    public async Task Comentar_devolve_201_com_o_autor_o_texto_e_a_data()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        // O relógio anda para que a data do comentário não se confunda com a da abertura.
        api.Relogio.Avancar(TimeSpan.FromHours(1));
        var resposta = await ComentarAsync(cliente, "Qual é o número da nota?");

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.Null(resposta.Headers.Location);

        var comentario = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        var usuarioFixo = new UsuarioFixo();
        Assert.Equal(usuarioFixo.Id, comentario.GetProperty("autor").GetProperty("id").GetGuid());
        Assert.Equal(usuarioFixo.Nome, comentario.GetProperty("autor").GetProperty("nome").GetString());
        Assert.Equal("Qual é o número da nota?", comentario.GetProperty("texto").GetString());
        Assert.Equal(ApiDeTeste.Agora.AddHours(1), comentario.GetProperty("comentadoEm").GetDateTimeOffset());
    }

    [Fact]
    public async Task Ignora_o_autor_enviado_no_corpo()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        var outraPessoa = Guid.NewGuid();

        var resposta = await cliente.PostAsJsonAsync("/api/tickets/1/comentarios", new
        {
            texto = "Qual é o número da nota?",
            autorId = outraPessoa,
            autor = new { id = outraPessoa, nome = "Outra pessoa" },
        });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var comentario = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new UsuarioFixo().Id, comentario.GetProperty("autor").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task O_detalhe_mostra_os_comentarios_do_mais_antigo_para_o_mais_novo()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        api.Relogio.Avancar(TimeSpan.FromHours(1));
        await ComentarAsync(cliente, "Qual é o número da nota?");
        api.Relogio.Avancar(TimeSpan.FromHours(1));
        await ComentarAsync(cliente, "É a nota 1234.");

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");

        var comentarios = chamado.GetProperty("comentarios").EnumerateArray().ToList();
        Assert.Equal(
            ["Qual é o número da nota?", "É a nota 1234."],
            comentarios.Select(comentario => comentario.GetProperty("texto").GetString()));
        Assert.Equal(
            [ApiDeTeste.Agora.AddHours(1), ApiDeTeste.Agora.AddHours(2)],
            comentarios.Select(comentario => comentario.GetProperty("comentadoEm").GetDateTimeOffset()));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "texto": null }""")]
    [InlineData("""{ "texto": "   " }""")]
    public async Task Recusa_texto_ausente_nulo_ou_so_com_espacos(string json)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        using var corpo = new StringContent(json, Encoding.UTF8, "application/json");

        var resposta = await cliente.PostAsync("/api/tickets/1/comentarios", corpo);

        await AssertErroNoTextoAsync(resposta, "O comentário é obrigatório.");
    }

    [Fact]
    public async Task Recusa_texto_com_2001_caracteres()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        var resposta = await ComentarAsync(cliente, new string('a', 2001));

        await AssertErroNoTextoAsync(resposta, "O comentário deve ter até 2000 caracteres.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Aceita_texto_com_2000_caracteres_sem_contar_os_espacos_das_pontas(string espacos)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        var texto = new string('a', 2000);

        var resposta = await ComentarAsync(cliente, $"{espacos}{texto}{espacos}");

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var comentario = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(texto, comentario.GetProperty("texto").GetString());
    }

    [Fact]
    public async Task Comentar_um_chamado_fechado_devolve_422_com_o_motivo_e_nao_guarda_o_comentario()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await cliente.PatchAsJsonAsync("/api/tickets/1/status", new { status = "Fechado" });

        var resposta = await ComentarAsync(cliente, "O erro voltou.");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Um chamado fechado não recebe comentários.", problema?.Detail);

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal(0, chamado.GetProperty("comentarios").GetArrayLength());
    }

    [Fact]
    public async Task Chamado_resolvido_aceita_comentario_e_continua_resolvido()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await cliente.PostAsync("/api/tickets/1/assumir", content: null);
        await cliente.PatchAsJsonAsync("/api/tickets/1/status", new { status = "Resolvido" });

        var resposta = await ComentarAsync(cliente, "A nota saiu, obrigado.");

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        // Confere também o status: se a resolução tivesse falhado, o comentário seria aceito do mesmo jeito.
        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal("Resolvido", chamado.GetProperty("status").GetString());
        Assert.Equal(1, chamado.GetProperty("comentarios").GetArrayLength());
    }

    [Fact]
    public async Task Numero_inexistente_devolve_404_em_problem_details()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var resposta = await cliente.PostAsJsonAsync(
            "/api/tickets/99/comentarios", new { texto = "Qual é o número da nota?" });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);

        // A mensagem separa o chamado que não existe da rota que não existe, que também devolve 404.
        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Chamado não encontrado.", problema?.Detail);
    }

    private static Task<HttpResponseMessage> ComentarAsync(HttpClient cliente, string texto) =>
        cliente.PostAsJsonAsync("/api/tickets/1/comentarios", new { texto });

    private static async Task AssertErroNoTextoAsync(HttpResponseMessage resposta, string mensagem)
    {
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var problema = await resposta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        var erro = Assert.Single(problema!.Errors);
        Assert.Equal("texto", erro.Key);
        Assert.Equal([mensagem], erro.Value);
    }
}
