using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeskFlow.IntegrationTests;

public class AlterarPerfilTests
{
    private const string Senha = "Exemplo@123";

    // O perfil igual ao atual também é aceito, e continua o mesmo.
    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    [InlineData(Perfil.Admin)]
    public async Task O_admin_altera_o_perfil_de_outra_pessoa_e_so_o_dela(Perfil novo)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var carla = await GravarCarlaAsync(api);
        var bruno = await GravarBrunoAsync(api, Perfil.Cliente);
        api.Entrar(cliente, carla);

        var resposta = await AlterarAsync(cliente, bruno.Id, novo);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(novo, await LerPerfilAsync(api, bruno));
        Assert.Equal(Perfil.Agente, await LerPerfilAsync(api, api.Ana));
        Assert.Equal(Perfil.Admin, await LerPerfilAsync(api, carla));
    }

    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Admin)]
    public async Task Alterar_o_proprio_perfil_devolve_422_mesmo_com_o_perfil_igual(Perfil novo)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var carla = await GravarCarlaAsync(api);
        api.Entrar(cliente, carla);

        var resposta = await AlterarAsync(cliente, carla.Id, novo);

        await AssertProblemaAsync(
            resposta, HttpStatusCode.UnprocessableEntity, "Você não pode alterar o próprio perfil.");
        Assert.Equal(Perfil.Admin, await LerPerfilAsync(api, carla));
    }

    [Fact]
    public async Task Pessoa_inexistente_devolve_404()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        api.Entrar(cliente, await GravarCarlaAsync(api));

        var resposta = await AlterarAsync(cliente, Guid.NewGuid(), Perfil.Agente);

        await AssertProblemaAsync(resposta, HttpStatusCode.NotFound, "Usuário não encontrado.");
    }

    [Theory]
    [InlineData("{}", "perfil", "O perfil é obrigatório.")]
    [InlineData("""{ "perfil": null }""", "perfil", "O perfil é obrigatório.")]
    [InlineData("""{ "perfil": "Gerente" }""", "$.perfil", "O valor informado não é válido.")]
    [InlineData("""{ "perfil": 2 }""", "$.perfil", "O valor informado não é válido.")]
    public async Task Recusa_perfil_ausente_nulo_desconhecido_ou_numerico(string json, string chave, string mensagem)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var bruno = await GravarBrunoAsync(api, Perfil.Cliente);
        api.Entrar(cliente, await GravarCarlaAsync(api));
        using var corpo = new StringContent(json, Encoding.UTF8, "application/json");

        var resposta = await cliente.PatchAsync(Rota(bruno.Id), corpo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var problema = await resposta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        var erro = Assert.Single(problema!.Errors);
        Assert.Equal(chave, erro.Key);
        Assert.Equal([mensagem], erro.Value);
        Assert.Equal(Perfil.Cliente, await LerPerfilAsync(api, bruno));
    }

    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    public async Task Cliente_e_agente_recebem_403_e_nada_muda(Perfil perfil)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        api.Entrar(cliente, await GravarBrunoAsync(api, perfil));

        await AssertAcessoNegadoAsync(await AlterarAsync(cliente, api.Ana.Id, Perfil.Cliente));

        Assert.Equal(Perfil.Agente, await LerPerfilAsync(api, api.Ana));
    }

    // Pela rota, a policy responde antes e esconderia a falta da segunda verificação. Aqui ela é trocada por uma que aceita
    // qualquer pessoa que entrou. No banco, o Bruno já é Admin: assim, a recusa só pode vir do perfil do token.
    // A pessoa inexistente prova a ordem: se ela fosse procurada antes, a resposta seria 404.
    [Fact]
    public async Task Sem_a_policy_o_caso_de_uso_ainda_recusa_pelo_perfil_do_token_antes_de_procurar_a_pessoa()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        await using var apiSemPolicy = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<AuthorizationOptions>(options =>
                options.AddPolicy(Politicas.Admin, policy => policy.RequireAuthenticatedUser()))));
        using var cliente = apiSemPolicy.CreateClient();
        var bruno = await GravarBrunoAsync(api, Perfil.Cliente);
        api.Entrar(cliente, bruno);
        await PromoverNoBancoAsync(api, bruno);

        await AssertAcessoNegadoAsync(await AlterarAsync(cliente, api.Ana.Id, Perfil.Cliente));
        await AssertAcessoNegadoAsync(await AlterarAsync(cliente, Guid.NewGuid(), Perfil.Cliente));

        Assert.Equal(Perfil.Agente, await LerPerfilAsync(api, api.Ana));
    }

    // O inverso do teste anterior: o caso de uso é levado a crer que quem pede é a Carla, uma admin. Sem a policy na rota, a
    // mudança seria aceita.
    [Fact]
    public async Task Sem_a_verificacao_do_caso_de_uso_a_policy_ainda_devolve_o_mesmo_403()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        var carla = await GravarCarlaAsync(api);
        await using var apiSemVerificacao = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<IUsuarioAtual>(_ => new UsuarioAtualDeTeste(carla))));
        using var cliente = apiSemVerificacao.CreateClient();
        api.Entrar(cliente, await GravarBrunoAsync(api, Perfil.Cliente));

        await AssertAcessoNegadoAsync(await AlterarAsync(cliente, api.Ana.Id, Perfil.Cliente));

        Assert.Equal(Perfil.Agente, await LerPerfilAsync(api, api.Ana));
    }

    // Sem a conferência no banco, os dois se rebaixariam em sequência, e o sistema ficaria sem Admin (RN-09).
    [Fact]
    public async Task O_admin_rebaixado_nao_altera_mais_ninguem_mesmo_com_o_token_antigo()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var clienteDaCarla = api.CreateClient();
        using var clienteDoBruno = api.CreateClient();
        var carla = await GravarCarlaAsync(api);
        var bruno = await GravarBrunoAsync(api, Perfil.Admin);
        api.Entrar(clienteDaCarla, carla);
        api.Entrar(clienteDoBruno, bruno);

        var rebaixar = await AlterarAsync(clienteDaCarla, bruno.Id, Perfil.Cliente);
        var revidar = await AlterarAsync(clienteDoBruno, carla.Id, Perfil.Cliente);

        Assert.Equal(HttpStatusCode.NoContent, rebaixar.StatusCode);
        await AssertAcessoNegadoAsync(revidar);
        Assert.Equal(Perfil.Admin, await LerPerfilAsync(api, carla));
    }

    // O painel, só de atendente, mostra qual perfil está valendo: antes de entrar de novo, vale o do token antigo (RF-11).
    [Theory]
    [InlineData(Perfil.Cliente, Perfil.Agente, HttpStatusCode.Forbidden, HttpStatusCode.OK)]
    [InlineData(Perfil.Agente, Perfil.Cliente, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    public async Task O_perfil_novo_so_vale_depois_de_entrar_de_novo(
        Perfil atual, Perfil novo, HttpStatusCode comOTokenAntigo, HttpStatusCode comOTokenNovo)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var clienteDaCarla = api.CreateClient();
        using var clienteDoBruno = api.CreateClient();
        var bruno = await GravarBrunoAsync(api, atual);
        api.Entrar(clienteDaCarla, await GravarCarlaAsync(api));
        await EntrarPelaApiAsync(clienteDoBruno, bruno);

        var alterar = await AlterarAsync(clienteDaCarla, bruno.Id, novo);
        Assert.Equal(HttpStatusCode.NoContent, alterar.StatusCode);

        var antes = await clienteDoBruno.GetAsync("/api/painel");
        var perfil = await EntrarPelaApiAsync(clienteDoBruno, bruno);
        var depois = await clienteDoBruno.GetAsync("/api/painel");

        Assert.Equal(comOTokenAntigo, antes.StatusCode);
        Assert.Equal(novo.ToString(), perfil);
        Assert.Equal(comOTokenNovo, depois.StatusCode);
    }

    private static string Rota(Guid id) => $"/api/usuarios/{id}/perfil";

    private static Task<HttpResponseMessage> AlterarAsync(HttpClient cliente, Guid id, Perfil perfil) =>
        cliente.PatchAsJsonAsync(Rota(id), new { perfil = perfil.ToString() });

    private static Task<Usuario> GravarCarlaAsync(ApiDeTeste api) =>
        api.GravarUsuarioAsync("Carla Mendes", "carla@empresa.com", Perfil.Admin);

    // Com o hash de uma senha de verdade, porque um dos testes entra pela rota de login.
    private static async Task<Usuario> GravarBrunoAsync(ApiDeTeste api, Perfil perfil)
    {
        var bruno = Usuario.Criar(
            "Bruno Lima", Email.Criar("bruno@empresa.com"), new HashDeSenha().Gerar(Senha), perfil);

        await using var contexto = SqlServerDeTeste.CriarContexto(api.Conexao);

        contexto.Usuarios.Add(bruno);
        await contexto.SaveChangesAsync();

        return bruno;
    }

    private static async Task PromoverNoBancoAsync(ApiDeTeste api, Usuario usuario)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(api.Conexao);

        var gravado = await contexto.Usuarios.SingleAsync(pessoa => pessoa.Id == usuario.Id);
        gravado.AlterarPerfil(Perfil.Admin, api.Ana.Id);
        await contexto.SaveChangesAsync();
    }

    private static async Task<string?> EntrarPelaApiAsync(HttpClient cliente, Usuario usuario)
    {
        var resposta = await cliente.PostAsJsonAsync(
            "/api/auth/login", new { email = usuario.Email.Valor, senha = Senha });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var acesso = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", acesso.GetProperty("token").GetString());

        return acesso.GetProperty("perfil").GetString();
    }

    private static async Task<Perfil> LerPerfilAsync(ApiDeTeste api, Usuario usuario)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(api.Conexao);

        return await contexto.Usuarios
            .Where(pessoa => pessoa.Id == usuario.Id)
            .Select(pessoa => pessoa.Perfil)
            .SingleAsync();
    }

    private static Task AssertAcessoNegadoAsync(HttpResponseMessage resposta) =>
        AssertProblemaAsync(resposta, HttpStatusCode.Forbidden, "Você não tem permissão para fazer isso.");

    private static async Task AssertProblemaAsync(
        HttpResponseMessage resposta, HttpStatusCode status, string mensagem)
    {
        Assert.Equal(status, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((int)status, problema?.Status);
        Assert.Equal(mensagem, problema?.Detail);
    }
}
