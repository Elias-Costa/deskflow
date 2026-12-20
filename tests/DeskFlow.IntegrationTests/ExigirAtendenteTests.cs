using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Common;
using DeskFlow.Application.Painel;
using DeskFlow.Application.Tickets;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DeskFlow.IntegrationTests;

public class ExigirAtendenteTests
{
    private const int NumeroInexistente = 99;

    [Theory]
    [InlineData("POST", "/api/tickets/1/assumir")]
    [InlineData("PATCH", "/api/tickets/1/status")]
    [InlineData("GET", "/api/painel")]
    public async Task Cliente_recebe_403_em_problem_details_nas_rotas_de_atendente(string metodo, string rota)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        api.Entrar(cliente, await GravarBrunoAsync(api));

        await AssertAcessoNegadoAsync(await EnviarAsync(cliente, metodo, rota));
    }

    // Uma resposta diferente para algum dos três diria ao cliente quais números existem (RN-07).
    [Theory]
    [InlineData("POST", "assumir")]
    [InlineData("PATCH", "status")]
    public async Task A_recusa_e_igual_para_o_chamado_do_cliente_o_alheio_e_o_inexistente_e_nada_muda(
        string metodo, string acao)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var alheio = await AbrirAsync(cliente);
        api.Entrar(cliente, await GravarBrunoAsync(api));
        var proprio = await AbrirAsync(cliente);

        await AssertAcessoNegadoAsync(await EnviarAsync(cliente, metodo, $"/api/tickets/{proprio}/{acao}"));
        await AssertAcessoNegadoAsync(await EnviarAsync(cliente, metodo, $"/api/tickets/{alheio}/{acao}"));
        await AssertAcessoNegadoAsync(await EnviarAsync(cliente, metodo, $"/api/tickets/{NumeroInexistente}/{acao}"));

        api.Entrar(cliente, api.Ana);
        await AssertAbertoSemResponsavelAsync(cliente, proprio);
        await AssertAbertoSemResponsavelAsync(cliente, alheio);
    }

    [Theory]
    [InlineData(Perfil.Agente)]
    [InlineData(Perfil.Admin)]
    public async Task Agente_e_admin_assumem_mudam_o_status_e_veem_o_painel(Perfil perfil)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var paraAssumir = await AbrirAsync(cliente);
        var paraFechar = await AbrirAsync(cliente);
        api.Entrar(cliente, await api.GravarUsuarioAsync("Carla Mendes", "carla@empresa.com", perfil));

        var assumir = await EnviarAsync(cliente, "POST", $"/api/tickets/{paraAssumir}/assumir");
        var fechar = await EnviarAsync(cliente, "PATCH", $"/api/tickets/{paraFechar}/status");
        var painel = await EnviarAsync(cliente, "GET", "/api/painel");

        Assert.Equal(HttpStatusCode.NoContent, assumir.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, fechar.StatusCode);
        Assert.Equal(HttpStatusCode.OK, painel.StatusCode);
    }

    // Pela rota, a policy responde antes e esconderia a falta da segunda verificação. Aqui ela é trocada por uma que aceita
    // qualquer pessoa que entrou, como se alguém a tivesse esquecido no controller.
    [Theory]
    [InlineData("POST", "/api/tickets/1/assumir")]
    [InlineData("PATCH", "/api/tickets/1/status")]
    [InlineData("GET", "/api/painel")]
    public async Task Sem_a_policy_o_caso_de_uso_ainda_devolve_o_mesmo_403(string metodo, string rota)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        await using var apiSemPolicy = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<AuthorizationOptions>(options =>
                options.AddPolicy(Politicas.Atendente, policy => policy.RequireAuthenticatedUser()))));
        using var cliente = apiSemPolicy.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        api.Entrar(cliente, await GravarBrunoAsync(api));

        await AssertAcessoNegadoAsync(await EnviarAsync(cliente, metodo, rota));
    }

    // O inverso do teste anterior: o token é de um cliente, mas o caso de uso é levado a crer que quem pede é a Ana, uma
    // atendente. Sem a policy na rota, a ação seria aceita.
    [Theory]
    [InlineData("POST", "/api/tickets/1/assumir")]
    [InlineData("PATCH", "/api/tickets/1/status")]
    [InlineData("GET", "/api/painel")]
    public async Task Sem_a_verificacao_do_caso_de_uso_a_policy_ainda_devolve_o_mesmo_403(string metodo, string rota)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        await using var apiSemVerificacao = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<IUsuarioAtual>(_ => new UsuarioAtualDeTeste(api.Ana))));
        using var cliente = apiSemVerificacao.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        api.Entrar(cliente, await GravarBrunoAsync(api));

        await AssertAcessoNegadoAsync(await EnviarAsync(cliente, metodo, rota));
    }

    // O número inexistente prova a ordem: se o chamado fosse procurado antes, a exceção seria a de não encontrado.
    [Fact]
    public async Task Assumir_e_mudar_o_status_recusam_o_cliente_antes_de_procurar_o_chamado()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        var bruno = await GravarBrunoAsync(api);
        await using var contexto = SqlServerDeTeste.CriarContexto(api.Conexao);
        var proprio = Ticket.Abrir(
            "Nota fiscal rejeitada",
            "A venda de sementes não gera a nota.",
            Prioridade.Alta,
            Modulo.Fiscal,
            bruno.Id,
            ApiDeTeste.Agora);
        contexto.Tickets.Add(proprio);
        await contexto.SaveChangesAsync();

        var tickets = new TicketService(contexto, new UsuarioAtualDeTeste(bruno), api.Relogio);
        var fechar = new AlterarStatusRequest { Status = StatusTicket.Fechado };

        foreach (var id in new[] { proprio.Id, NumeroInexistente })
        {
            await Assert.ThrowsAsync<AcessoNegadoException>(
                () => tickets.AssumirAsync(id, CancellationToken.None));
            await Assert.ThrowsAsync<AcessoNegadoException>(
                () => tickets.AlterarStatusAsync(id, fechar, CancellationToken.None));
        }

        Assert.Equal(StatusTicket.Aberto, proprio.Status);
        Assert.Null(proprio.ResponsavelId);
    }

    // A consulta usada aqui sempre falha: se ela fosse chamada antes da conferência, a exceção seria outra.
    [Fact]
    public async Task O_painel_recusa_o_cliente_antes_de_consultar()
    {
        var bruno = Usuario.Criar("Bruno Lima", Email.Criar("bruno@empresa.com"), "hash-de-exemplo", Perfil.Cliente);
        var painel = new PainelService(new PainelQuebrado(), new UsuarioAtualDeTeste(bruno));

        await Assert.ThrowsAsync<AcessoNegadoException>(() => painel.ConsultarAsync(CancellationToken.None));
    }

    private static Task<Usuario> GravarBrunoAsync(ApiDeTeste api) =>
        api.GravarUsuarioAsync("Bruno Lima", "bruno@empresa.com", Perfil.Cliente);

    private static async Task<int> AbrirAsync(HttpClient cliente)
    {
        var chamado = await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        return chamado.GetProperty("id").GetInt32();
    }

    private static async Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, string metodo, string rota)
    {
        using var requisicao = new HttpRequestMessage(new HttpMethod(metodo), rota);

        // Das três rotas, só a de mudar o status lê o corpo. Fechar é permitido num chamado aberto, então a recusa só pode
        // vir do perfil.
        if (metodo == "PATCH")
        {
            requisicao.Content = JsonContent.Create(new { status = "Fechado" });
        }

        return await cliente.SendAsync(requisicao);
    }

    private static async Task AssertAcessoNegadoAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(403, problema?.Status);
        Assert.Equal("Você não tem permissão para fazer isso.", problema?.Detail);
    }

    private static async Task AssertAbertoSemResponsavelAsync(HttpClient cliente, int id)
    {
        var chamado = await cliente.GetFromJsonAsync<JsonElement>($"/api/tickets/{id}");

        Assert.Equal("Aberto", chamado.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, chamado.GetProperty("responsavel").ValueKind);
    }

    private sealed class UsuarioAtualDeTeste(Usuario usuario) : IUsuarioAtual
    {
        public Guid Id => usuario.Id;
        public string Nome => usuario.Nome;
        public Perfil Perfil => usuario.Perfil;
    }
}
