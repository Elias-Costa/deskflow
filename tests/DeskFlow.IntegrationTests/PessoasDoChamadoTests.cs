using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeskFlow.IntegrationTests;

// Os chamados são gravados direto no banco porque, pela API, todos seriam da mesma pessoa.
public class PessoasDoChamadoTests
{
    [Fact]
    public async Task Lista_e_detalhe_mostram_o_nome_de_cada_pessoa()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var solicitante = Usuario.Criar("Bruno Lima", Email.Criar("bruno@empresa.com"), "hash-de-exemplo", Perfil.Cliente);
        var responsavel = Usuario.Criar("Carla Mendes", Email.Criar("carla@empresa.com"), "hash-de-exemplo", Perfil.Agente);
        var autor = Usuario.Criar("Diego Rocha", Email.Criar("diego@empresa.com"), "hash-de-exemplo", Perfil.Agente);
        var ticket = AbrirTicket(solicitante.Id);
        ticket.Assumir(responsavel.Id);
        ticket.Comentar(autor.Id, "Qual é o número da nota?", ApiDeTeste.Agora);
        await GravarAsync(api.Conexao, solicitante, responsavel, autor, ticket);

        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets");
        var detalhe = await cliente.GetFromJsonAsync<JsonElement>($"/api/tickets/{ticket.Id}");

        var item = Assert.Single(lista.GetProperty("itens").EnumerateArray());
        AssertPessoa(solicitante, item.GetProperty("solicitante"));
        AssertPessoa(responsavel, item.GetProperty("responsavel"));

        var comentario = Assert.Single(detalhe.GetProperty("comentarios").EnumerateArray());
        AssertPessoa(solicitante, detalhe.GetProperty("solicitante"));
        AssertPessoa(responsavel, detalhe.GetProperty("responsavel"));
        AssertPessoa(autor, comentario.GetProperty("autor"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public async Task A_lista_usa_no_maximo_2_comandos_e_nao_le_descricao_nem_hash(int quantidade)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        var pessoas = CriarAgentes(quantidade);
        await GravarAsync(api.Conexao, [.. pessoas, .. pessoas.Select(AbrirEAssumirTicket)]);

        var comandos = new ComandosSqlDeTeste();
        await using var apiObservada = Observar(api, comandos);
        using var cliente = apiObservada.CreateClient();

        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets?tamanhoPagina=30");

        Assert.Equal(quantidade, lista.GetProperty("itens").GetArrayLength());

        // O mínimo acusa um interceptor desligado, que não contaria comando nenhum e deixaria o teste passar.
        Assert.InRange(comandos.Textos.Count, 1, 2);
        Assert.All(comandos.Textos, sql =>
        {
            Assert.DoesNotContain("Descricao", sql);
            Assert.DoesNotContain("SenhaHash", sql);
        });
    }

    // Quem varia é o número de comentários: no detalhe, é por eles que uma consulta por pessoa apareceria.
    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public async Task O_detalhe_usa_no_maximo_2_comandos_e_nao_le_hash(int quantidade)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        var pessoas = CriarAgentes(quantidade);
        var ticket = AbrirEAssumirTicket(pessoas[0]);

        foreach (var pessoa in pessoas)
        {
            ticket.Comentar(pessoa.Id, "Qual é o número da nota?", ApiDeTeste.Agora);
        }

        await GravarAsync(api.Conexao, [.. pessoas, ticket]);

        var comandos = new ComandosSqlDeTeste();
        await using var apiObservada = Observar(api, comandos);
        using var cliente = apiObservada.CreateClient();

        var detalhe = await cliente.GetFromJsonAsync<JsonElement>($"/api/tickets/{ticket.Id}");

        Assert.Equal(quantidade, detalhe.GetProperty("comentarios").GetArrayLength());
        Assert.InRange(comandos.Textos.Count, 1, 2);
        Assert.All(comandos.Textos, sql => Assert.DoesNotContain("SenhaHash", sql));
    }

    private static WebApplicationFactory<Program> Observar(ApiDeTeste api, ComandosSqlDeTeste comandos) =>
        api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(comandos))));

    private static List<Usuario> CriarAgentes(int quantidade) =>
        Enumerable.Range(1, quantidade)
            .Select(i => Usuario.Criar(
                $"Pessoa {i}", Email.Criar($"pessoa{i}@empresa.com"), "hash-de-exemplo", Perfil.Agente))
            .ToList();

    private static Ticket AbrirEAssumirTicket(Usuario pessoa)
    {
        var ticket = AbrirTicket(pessoa.Id);
        ticket.Assumir(pessoa.Id);

        return ticket;
    }

    private static Ticket AbrirTicket(Guid solicitanteId) =>
        Ticket.Abrir(
            "Nota fiscal rejeitada",
            "A venda de sementes não gera a nota.",
            Prioridade.Alta,
            Modulo.Fiscal,
            solicitanteId,
            ApiDeTeste.Agora);

    private static async Task GravarAsync(string conexao, params object[] entidades)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        contexto.AddRange(entidades);
        await contexto.SaveChangesAsync();
    }

    private static void AssertPessoa(Usuario esperada, JsonElement pessoa)
    {
        Assert.Equal(esperada.Id, pessoa.GetProperty("id").GetGuid());
        Assert.Equal(esperada.Nome, pessoa.GetProperty("nome").GetString());
    }
}
