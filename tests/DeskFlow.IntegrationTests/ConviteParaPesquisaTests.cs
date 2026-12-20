using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Application.Tickets;
using DeskFlow.Domain.Tickets;
using DeskFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeskFlow.IntegrationTests;

public class ConviteParaPesquisaTests
{
    private const string Convite = "Convite para a pesquisa de satisfação";

    [Fact]
    public async Task Resolver_registra_no_log_o_convite_com_o_numero_e_a_data_da_resolucao()
    {
        var log = new LogDeTeste();
        await using var api = await ApiDeTeste.CriarAsync();
        await using var apiComLog = ComLog(api, log);
        using var cliente = apiComLog.CreateClient();

        // Resolve o segundo para que um número errado, como o zero que o chamado tem antes de salvar, não se passe pelo certo.
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await ResolverAsync(cliente, 2);

        var convite = Assert.Single(Convites(log));
        Assert.Contains("chamado 2,", convite);

        // O instante do relógio dos testes, no formato em que sai no log.
        Assert.Contains("2026-01-05 09:00:00 +00:00", convite);
    }

    [Fact]
    public async Task Quando_o_tratador_roda_outra_conexao_ja_le_o_chamado_resolvido()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        var tratador = new TratadorQueLeOChamado(api.Conexao);
        await using var apiComTratador = ComTratador(api, tratador);
        using var cliente = apiComTratador.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        await ResolverAsync(cliente, 1);

        Assert.Equal([StatusTicket.Resolvido], tratador.StatusLidos);
    }

    [Fact]
    public async Task Resolucao_recusada_pelo_banco_nao_chama_o_tratador()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        var tratador = new TratadorQueLeOChamado(api.Conexao);
        await using var apiComTratador = ComTratador(api, tratador);
        using var cliente = apiComTratador.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await AssumirAsync(cliente, 1);
        await using var contexto = SqlServerDeTeste.CriarContexto(api.Conexao);
        await contexto.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Tickets ADD CONSTRAINT RecusaDeTeste CHECK (Status <> 'Resolvido')");

        var resposta = await AlterarStatusAsync(cliente, 1, "Resolvido");

        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
        Assert.Empty(tratador.StatusLidos);
    }

    [Fact]
    public async Task Falha_do_tratador_vai_para_o_log_e_o_chamado_continua_resolvido()
    {
        var log = new LogDeTeste();
        var tratador = new TratadorQueFalha();
        await using var api = await ApiDeTeste.CriarAsync();
        await using var apiComFalha = api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<ILoggerProvider>(log);
                services.AddSingleton<ITratadorDeTicketResolvido>(tratador);
            }));
        using var cliente = apiComFalha.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await AssumirAsync(cliente, 1);

        var resposta = await AlterarStatusAsync(cliente, 1, "Resolvido");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);

        var chamado = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");
        Assert.Equal("Resolvido", chamado.GetProperty("status").GetString());

        // Uma vez só, como erro: se a exceção também saísse do interceptor, o tratamento de erros da API a registraria de novo.
        Assert.Same(tratador.Excecao, Assert.Single(log.Erros));
        var registro = Assert.Single(log.Mensagens, mensagem => mensagem.Contains(tratador.Excecao.Message));
        Assert.Contains("chamado 1 ", registro);
    }

    [Fact]
    public async Task Fechar_um_chamado_resolvido_nao_registra_outro_convite()
    {
        var log = new LogDeTeste();
        await using var api = await ApiDeTeste.CriarAsync();
        await using var apiComLog = ComLog(api, log);
        using var cliente = apiComLog.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await ResolverAsync(cliente, 1);

        var resposta = await AlterarStatusAsync(cliente, 1, "Fechado");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Single(Convites(log));
    }

    [Fact]
    public async Task Subir_em_desenvolvimento_num_banco_novo_nao_registra_convite()
    {
        var log = new LogDeTeste();
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();
        await using var api = ApiComBanco.Criar("Development", conexao);
        await using var apiComLog = api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(log)));

        // Criar a fábrica não inicia a API. Quem inicia é o primeiro cliente, e a carga dos exemplos roda antes dele.
        using var cliente = apiComLog.CreateClient();

        Assert.Empty(Convites(log));
    }

    [Fact]
    public async Task Salvar_de_novo_no_mesmo_contexto_nao_repete_o_evento()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        await AssumirAsync(cliente, 1);

        // Criado aqui, e não pedido à API, porque a API salva uma vez só por requisição.
        var tratador = new TratadorQueLeOChamado(api.Conexao);
        var opcoes = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(api.Conexao)
            .AddInterceptors(new PublicarEventosInterceptor(tratador, NullLogger<PublicarEventosInterceptor>.Instance))
            .Options;
        await using var contexto = new AppDbContext(opcoes);
        var chamado = await contexto.Tickets.SingleAsync();
        chamado.AlterarStatus(StatusTicket.Resolvido, ApiDeTeste.Agora);

        await contexto.SaveChangesAsync();
        await contexto.SaveChangesAsync();

        Assert.Single(tratador.StatusLidos);
    }

    private static WebApplicationFactory<Program> ComLog(ApiDeTeste api, LogDeTeste log) =>
        api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(log)));

    // Entre dois registros do mesmo tipo vale o último, e este vem depois do Program.cs.
    private static WebApplicationFactory<Program> ComTratador(ApiDeTeste api, ITratadorDeTicketResolvido tratador) =>
        api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(tratador)));

    private static IEnumerable<string> Convites(LogDeTeste log) =>
        log.Mensagens.Where(mensagem => mensagem.Contains(Convite));

    private static async Task AssumirAsync(HttpClient cliente, int id)
    {
        var resposta = await cliente.PostAsync($"/api/tickets/{id}/assumir", content: null);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    private static async Task ResolverAsync(HttpClient cliente, int id)
    {
        await AssumirAsync(cliente, id);

        var resposta = await AlterarStatusAsync(cliente, id, "Resolvido");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
    }

    private static Task<HttpResponseMessage> AlterarStatusAsync(HttpClient cliente, int id, string status) =>
        cliente.PatchAsJsonAsync($"/api/tickets/{id}/status", new { status });
}
