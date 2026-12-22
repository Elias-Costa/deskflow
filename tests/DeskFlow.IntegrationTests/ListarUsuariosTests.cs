using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeskFlow.IntegrationTests;

public class ListarUsuariosTests
{
    private const string Rota = "/api/usuarios";

    // Gravados fora da ordem alfabética, para que a ordem da resposta não possa vir da ordem de gravação.
    [Fact]
    public async Task O_admin_recebe_todos_por_nome_so_com_id_nome_email_e_perfil()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var carla = await GravarCarlaAsync(api);
        var bruno = await api.GravarUsuarioAsync("Bruno Lima", "bruno@empresa.com", Perfil.Cliente);
        api.Entrar(cliente, carla);

        var usuarios = await ListarAsync(cliente);

        Assert.Collection(
            usuarios,
            usuario => AssertUsuario(api.Ana, "Agente", usuario),
            usuario => AssertUsuario(bruno, "Cliente", usuario),
            usuario => AssertUsuario(carla, "Admin", usuario));
    }

    // O desempate é conferido no SQL porque, com poucas pessoas, o banco costuma devolver os nomes iguais na ordem do Id mesmo
    // sem ninguém pedir, e um teste que olhasse só a resposta passaria sem ele.
    [Fact]
    public async Task A_lista_usa_um_comando_so_desempata_pelo_id_e_nao_le_o_hash()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        var carla = await GravarCarlaAsync(api);
        var comandos = new ComandosSqlDeTeste();
        await using var apiObservada = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(comandos))));
        using var cliente = apiObservada.CreateClient();
        api.Entrar(cliente, carla);

        await ListarAsync(cliente);

        var sql = Assert.Single(comandos.Textos);
        Assert.DoesNotContain("SenhaHash", sql);
        Assert.EndsWith("ORDER BY [u].[Nome], [u].[Id]", sql);
    }

    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    public async Task Cliente_e_agente_recebem_403(Perfil perfil)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        api.Entrar(cliente, await GravarDiegoAsync(api, perfil));

        await AssertAcessoNegadoAsync(await cliente.GetAsync(Rota));
    }

    // Pela rota, a policy responde antes e esconderia a falta da segunda verificação. Aqui ela é trocada por uma que aceita
    // qualquer pessoa que entrou, como se alguém a tivesse esquecido no controller.
    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    public async Task Sem_a_policy_o_caso_de_uso_ainda_devolve_o_mesmo_403(Perfil perfil)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        await using var apiSemPolicy = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<AuthorizationOptions>(options =>
                options.AddPolicy(Politicas.Admin, policy => policy.RequireAuthenticatedUser()))));
        using var cliente = apiSemPolicy.CreateClient();
        api.Entrar(cliente, await GravarDiegoAsync(api, perfil));

        await AssertAcessoNegadoAsync(await cliente.GetAsync(Rota));
    }

    // O inverso do teste anterior: o caso de uso é levado a crer que quem pede é a Carla, uma admin. Sem a policy na rota, a
    // lista seria devolvida.
    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    public async Task Sem_a_verificacao_do_caso_de_uso_a_policy_ainda_devolve_o_mesmo_403(Perfil perfil)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        var carla = await GravarCarlaAsync(api);
        await using var apiSemVerificacao = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<IUsuarioAtual>(_ => new UsuarioAtualDeTeste(carla))));
        using var cliente = apiSemVerificacao.CreateClient();
        api.Entrar(cliente, await GravarDiegoAsync(api, perfil));

        await AssertAcessoNegadoAsync(await cliente.GetAsync(Rota));
    }

    private static Task<Usuario> GravarCarlaAsync(ApiDeTeste api) =>
        api.GravarUsuarioAsync("Carla Mendes", "carla@empresa.com", Perfil.Admin);

    private static Task<Usuario> GravarDiegoAsync(ApiDeTeste api, Perfil perfil) =>
        api.GravarUsuarioAsync("Diego Rocha", "diego@empresa.com", perfil);

    private static async Task<List<JsonElement>> ListarAsync(HttpClient cliente)
    {
        var usuarios = await cliente.GetFromJsonAsync<JsonElement>(Rota);

        return usuarios.EnumerateArray().ToList();
    }

    private static void AssertUsuario(Usuario esperado, string perfil, JsonElement usuario)
    {
        // Os nomes de todos os campos, e não só os valores, para acusar um campo a mais, como o hash (RNF-13).
        Assert.Equal(
            ["id", "nome", "email", "perfil"],
            usuario.EnumerateObject().Select(campo => campo.Name));
        Assert.Equal(esperado.Id, usuario.GetProperty("id").GetGuid());
        Assert.Equal(esperado.Nome, usuario.GetProperty("nome").GetString());
        Assert.Equal(esperado.Email.Valor, usuario.GetProperty("email").GetString());
        Assert.Equal(perfil, usuario.GetProperty("perfil").GetString());
    }

    private static async Task AssertAcessoNegadoAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(403, problema?.Status);
        Assert.Equal("Você não tem permissão para fazer isso.", problema?.Detail);
    }
}
