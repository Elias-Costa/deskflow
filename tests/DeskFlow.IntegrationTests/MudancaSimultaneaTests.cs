using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DeskFlow.IntegrationTests;

public class MudancaSimultaneaTests
{
    private const string Recusa =
        "Outra pessoa alterou o chamado ao mesmo tempo. Confira como ele está agora e tente novamente.";

    [Fact]
    public async Task O_banco_recusa_a_segunda_mudanca_e_mantem_a_primeira()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var bruno = await GravarBrunoAsync(api);
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        await using var primeiro = SqlServerDeTeste.CriarContexto(api.Conexao);
        await using var segundo = SqlServerDeTeste.CriarContexto(api.Conexao);

        // Os dois leem antes de qualquer gravação: é o que faz a segunda mudança partir de uma versão antiga.
        var lidoPeloPrimeiro = await primeiro.Tickets.SingleAsync();
        var lidoPeloSegundo = await segundo.Tickets.SingleAsync();

        lidoPeloPrimeiro.Assumir(bruno.Id);
        await primeiro.SaveChangesAsync();

        lidoPeloSegundo.AlterarStatus(StatusTicket.Fechado, ApiDeTeste.Agora);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => segundo.SaveChangesAsync());

        await using var contexto = SqlServerDeTeste.CriarContexto(api.Conexao);
        var gravado = await contexto.Tickets.SingleAsync();
        Assert.Equal(StatusTicket.EmAtendimento, gravado.Status);
        Assert.Equal(bruno.Id, gravado.ResponsavelId);
    }

    [Fact]
    public async Task Assumir_um_chamado_que_outra_pessoa_acabou_de_assumir_devolve_409_e_mantem_o_responsavel()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var bruno = await GravarBrunoAsync(api);
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await using var apiComConflito = ComConflito(api, bruno);
        using var clienteComConflito = apiComConflito.CreateClient();

        var resposta = await clienteComConflito.PostAsync("/api/tickets/1/assumir", content: null);

        await ConferirRecusaAsync(resposta);

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal(bruno.Id, chamado.GetProperty("responsavel").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Resolver_um_chamado_que_outra_pessoa_acabou_de_alterar_devolve_409_e_nao_registra_convite()
    {
        var log = new LogDeTeste();
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var bruno = await GravarBrunoAsync(api);
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        var assumir = await cliente.PostAsync("/api/tickets/1/assumir", content: null);
        Assert.Equal(HttpStatusCode.NoContent, assumir.StatusCode);
        await using var apiComConflito = ComConflito(api, bruno, log);
        using var clienteComConflito = apiComConflito.CreateClient();

        var resposta = await clienteComConflito.PatchAsJsonAsync("/api/tickets/1/status", new { status = "Resolvido" });

        await ConferirRecusaAsync(resposta);

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal("EmAtendimento", chamado.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("resolvidoEm").ValueKind);
        Assert.Equal(bruno.Id, chamado.GetProperty("responsavel").GetProperty("id").GetGuid());

        // A primeira conferência acusa um log desligado, que também não teria convite nenhum.
        Assert.NotEmpty(log.Mensagens);
        Assert.DoesNotContain(log.Mensagens, mensagem => mensagem.Contains("Convite para a pesquisa de satisfação"));
    }

    [Fact]
    public async Task Comentar_um_chamado_que_outra_pessoa_acabou_de_alterar_devolve_201_e_mantem_as_duas_mudancas()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var bruno = await GravarBrunoAsync(api);
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await using var apiComConflito = ComConflito(api, bruno);
        using var clienteComConflito = apiComConflito.CreateClient();

        var resposta = await clienteComConflito.PostAsJsonAsync(
            "/api/tickets/1/comentarios", new { texto = "Qual é o número da nota?" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        // O responsável prova que o chamado mudou mesmo no meio do comentário.
        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal(bruno.Id, chamado.GetProperty("responsavel").GetProperty("id").GetGuid());
        var comentario = Assert.Single(chamado.GetProperty("comentarios").EnumerateArray());
        Assert.Equal("Qual é o número da nota?", comentario.GetProperty("texto").GetString());
    }

    private static Task<Usuario> GravarBrunoAsync(ApiDeTeste api) =>
        api.GravarUsuarioAsync("Bruno Lima", "bruno@empresa.com", Perfil.Agente);

    // Separada da API que prepara o chamado, porque nesta toda gravação provoca o conflito.
    private static WebApplicationFactory<Program> ComConflito(
        ApiDeTeste api, Usuario outraPessoa, LogDeTeste? log = null) =>
        api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.ConfigureDbContext<AppDbContext>(options =>
                options.AddInterceptors(new OutraPessoaAssumeAntes(api.Conexao, ticketId: 1, outraPessoa)));

            if (log is not null)
            {
                services.AddSingleton<ILoggerProvider>(log);
            }
        }));

    private static async Task ConferirRecusaAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(409, problema?.Status);
        Assert.Equal(Recusa, problema?.Detail);
    }
}
