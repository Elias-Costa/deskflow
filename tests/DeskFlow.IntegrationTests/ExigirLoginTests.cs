using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Seguranca;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DeskFlow.IntegrationTests;

public class ExigirLoginTests
{
    [Theory]
    [InlineData("POST", "/api/tickets")]
    [InlineData("GET", "/api/tickets")]
    [InlineData("GET", "/api/tickets/1")]
    [InlineData("PATCH", "/api/tickets/1/status")]
    [InlineData("POST", "/api/tickets/1/assumir")]
    [InlineData("POST", "/api/tickets/1/comentarios")]
    [InlineData("GET", "/api/painel")]
    public async Task Sem_token_as_rotas_de_chamado_e_o_painel_devolvem_401(string metodo, string rota)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = CriarClienteSemToken(api);
        using var requisicao = new HttpRequestMessage(new HttpMethod(metodo), rota);

        await AssertLoginExigidoAsync(await cliente.SendAsync(requisicao));
    }

    // O 400 vem da conferência dos campos, que só acontece depois de a autenticação deixar passar.
    [Theory]
    [InlineData("/api/auth/registrar")]
    [InlineData("/api/auth/login")]
    public async Task Sem_token_o_cadastro_e_o_login_continuam_abertos(string rota)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = CriarClienteSemToken(api);

        var resposta = await cliente.PostAsJsonAsync(rota, new { });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Sem_token_uma_rota_inexistente_continua_devolvendo_404()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = CriarClienteSemToken(api);

        var resposta = await cliente.GetAsync("/api/rota-que-nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    // Em cada caso, só um dos três valores está errado: assim, deixar de conferir qualquer um deles quebra um caso.
    [Theory]
    [InlineData("outra-chave-com-mais-de-32-caracteres", ApiDeTeste.EmissorDoToken, ApiDeTeste.AudienciaDoToken)]
    [InlineData(ApiDeTeste.ChaveDoToken, "outro-emissor", ApiDeTeste.AudienciaDoToken)]
    [InlineData(ApiDeTeste.ChaveDoToken, ApiDeTeste.EmissorDoToken, "outra-audiencia")]
    public async Task Token_com_outra_chave_outro_emissor_ou_outra_audiencia_devolve_401(
        string chave, string emissor, string audiencia)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var opcoes = new JwtOptions { Chave = chave, Emissor = emissor, Audiencia = audiencia };
        var token = new GeradorDeToken(Options.Create(opcoes), api.Relogio).Gerar(api.Ana);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await AssertLoginExigidoAsync(await cliente.GetAsync("/api/tickets"));
    }

    [Fact]
    public async Task O_token_vale_ate_um_segundo_antes_das_2_horas_e_e_recusado_no_instante_delas()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        api.Relogio.Avancar(TimeSpan.FromHours(2) - TimeSpan.FromSeconds(1));
        var umSegundoAntes = await cliente.GetAsync("/api/tickets");

        api.Relogio.Avancar(TimeSpan.FromSeconds(1));
        var noInstante = await cliente.GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.OK, umSegundoAntes.StatusCode);
        await AssertLoginExigidoAsync(noInstante);
    }

    [Fact]
    public async Task O_token_e_recusado_antes_do_momento_em_que_foi_gerado()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        api.Relogio.Avancar(TimeSpan.FromSeconds(-1));

        await AssertLoginExigidoAsync(await cliente.GetAsync("/api/tickets"));
    }

    [Fact]
    public async Task O_solicitante_e_a_pessoa_do_token()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var bruno = await GravarBrunoAsync(api.Conexao);
        api.Entrar(cliente, bruno);

        var aberto = await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        var detalhe = await cliente.GetFromJsonAsync<JsonElement>("/api/tickets/1");

        // Os dois porque a resposta da abertura usa o nome do token, e a do detalhe, o que está no banco.
        AssertSolicitante(bruno, aberto);
        AssertSolicitante(bruno, detalhe);
    }

    private static HttpClient CriarClienteSemToken(ApiDeTeste api)
    {
        var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = null;

        return cliente;
    }

    private static async Task<Usuario> GravarBrunoAsync(string conexao)
    {
        var bruno = Usuario.Criar("Bruno Lima", "bruno@empresa.com", "hash-de-exemplo", Perfil.Cliente);

        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        contexto.Usuarios.Add(bruno);
        await contexto.SaveChangesAsync();

        return bruno;
    }

    private static async Task AssertLoginExigidoAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(401, problema?.Status);
        Assert.Equal("É preciso entrar no sistema para continuar.", problema?.Detail);
    }

    private static void AssertSolicitante(Usuario esperado, JsonElement chamado)
    {
        var solicitante = chamado.GetProperty("solicitante");

        Assert.Equal(esperado.Id, solicitante.GetProperty("id").GetGuid());
        Assert.Equal(esperado.Nome, solicitante.GetProperty("nome").GetString());
    }
}
