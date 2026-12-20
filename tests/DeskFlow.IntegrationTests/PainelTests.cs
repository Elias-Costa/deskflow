using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Api.Usuarios;
using DeskFlow.Domain.Tickets;
using DeskFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeskFlow.IntegrationTests;

// Os chamados são gravados direto no banco para que cada um tenha o seu momento de abertura, sem depender da ordem em que o
// relógio anda.
public class PainelTests
{
    // Com a prioridade Alta, que vence em 8 horas, quem abriu neste momento está no instante exato do prazo.
    private static readonly DateTimeOffset AberturaNoLimite = ApiDeTeste.Agora - TimeSpan.FromHours(8);

    private static readonly DateTimeOffset AberturaVencida = AberturaNoLimite - TimeSpan.FromSeconds(1);

    [Fact]
    public async Task Sem_chamados_os_cinco_status_vem_com_zero_na_ordem_do_fluxo()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var painel = await ConsultarAsync(cliente);

        Assert.Equal(
            [("Aberto", 0), ("EmAtendimento", 0), ("AguardandoCliente", 0), ("Resolvido", 0), ("Fechado", 0)],
            LerPorStatus(painel));
        Assert.Equal(0, LerAtrasados(painel));
    }

    // Cada status tem uma quantidade diferente: com números iguais, uma troca entre dois deles não apareceria.
    [Fact]
    public async Task Cada_status_vem_com_a_sua_quantidade()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await GravarAsync(
            api.Conexao,
            [
                .. CriarVarios(3, StatusTicket.Aberto),
                .. CriarVarios(1, StatusTicket.EmAtendimento),
                .. CriarVarios(5, StatusTicket.AguardandoCliente),
                .. CriarVarios(2, StatusTicket.Resolvido),
                .. CriarVarios(4, StatusTicket.Fechado),
            ]);

        var painel = await ConsultarAsync(cliente);

        Assert.Equal(
            [("Aberto", 3), ("EmAtendimento", 1), ("AguardandoCliente", 5), ("Resolvido", 2), ("Fechado", 4)],
            LerPorStatus(painel));
        Assert.Equal(0, LerAtrasados(painel));
    }

    [Fact]
    public async Task Atrasados_soma_so_quem_passou_do_prazo_sem_resolucao()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await GravarAsync(
            api.Conexao,
            [
                CriarTicket(StatusTicket.Aberto, AberturaVencida),
                CriarTicket(StatusTicket.EmAtendimento, AberturaVencida),
                CriarTicket(StatusTicket.AguardandoCliente, AberturaVencida),

                // Daqui para baixo, cada um escapa por um motivo: resolvido depois do prazo, fechado depois do prazo, no
                // instante exato do prazo e ainda com prazo.
                CriarTicket(StatusTicket.Resolvido, AberturaVencida),
                CriarTicket(StatusTicket.Fechado, AberturaVencida),
                CriarTicket(StatusTicket.Aberto, AberturaNoLimite),
                CriarTicket(StatusTicket.Aberto, ApiDeTeste.Agora),
            ]);

        var painel = await ConsultarAsync(cliente);

        Assert.Equal(3, LerAtrasados(painel));
    }

    // Há chamados em todos os status porque uma consulta por status só apareceria assim.
    [Fact]
    public async Task O_painel_usa_um_comando_so()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        await GravarAsync(
            api.Conexao,
            [.. Enum.GetValues<StatusTicket>().Select(status => CriarTicket(status, AberturaVencida))]);

        var comandos = new ComandosSqlDeTeste();
        await using var apiObservada = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(comandos))));
        using var cliente = apiObservada.CreateClient();

        await ConsultarAsync(cliente);

        Assert.Single(comandos.Textos);
    }

    private static IEnumerable<Ticket> CriarVarios(int quantidade, StatusTicket status) =>
        Enumerable.Range(1, quantidade).Select(_ => CriarTicket(status, ApiDeTeste.Agora));

    // Chega ao status pelas mudanças que a regra permite (RN-03), e sempre em Agora: quem abriu com o prazo já vencido é
    // resolvido depois dele.
    private static Ticket CriarTicket(StatusTicket status, DateTimeOffset abertoEm)
    {
        var usuarioId = new UsuarioFixo().Id;
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada",
            "A venda de sementes não gera a nota.",
            Prioridade.Alta,
            Modulo.Fiscal,
            usuarioId,
            abertoEm);

        if (status is StatusTicket.EmAtendimento or StatusTicket.AguardandoCliente or StatusTicket.Resolvido)
        {
            ticket.Assumir(usuarioId);
        }

        if (status is StatusTicket.AguardandoCliente or StatusTicket.Resolvido or StatusTicket.Fechado)
        {
            ticket.AlterarStatus(status, ApiDeTeste.Agora);
        }

        return ticket;
    }

    private static async Task GravarAsync(string conexao, Ticket[] tickets)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        contexto.Tickets.AddRange(tickets);
        await contexto.SaveChangesAsync();
    }

    private static async Task<JsonElement> ConsultarAsync(HttpClient cliente)
    {
        var resposta = await cliente.GetAsync("/api/painel");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static IEnumerable<(string Status, int Quantidade)> LerPorStatus(JsonElement painel) =>
        painel.GetProperty("porStatus").EnumerateArray()
            .Select(item => (item.GetProperty("status").GetString()!, item.GetProperty("quantidade").GetInt32()));

    private static int LerAtrasados(JsonElement painel) => painel.GetProperty("atrasados").GetInt32();
}
