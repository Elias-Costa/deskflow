using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Persistence;
using DeskFlow.Infrastructure.Seguranca;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DeskFlow.IntegrationTests;

public class EntrarTests
{
    private const string EmailDoBruno = "bruno@empresa.com";
    private const string Senha = "Exemplo@123";

    [Fact]
    public async Task Email_e_senha_corretos_devolvem_o_token_o_id_o_nome_e_o_perfil()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var usuario = await GravarUsuarioAsync(api.Conexao);

        var resposta = await EntrarAsync(cliente, EmailDoBruno, Senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var acesso = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(usuario.Id, acesso.GetProperty("id").GetGuid());
        Assert.Equal("Bruno Lima", acesso.GetProperty("nome").GetString());
        Assert.Equal("Cliente", acesso.GetProperty("perfil").GetString());

        // A lista inteira de campos, para que o hash da senha não passe a sair sem ninguém notar (RNF-13).
        Assert.Equal(["id", "nome", "perfil", "token"], acesso.EnumerateObject().Select(campo => campo.Name).Order());

        var token = new JsonWebTokenHandler().ReadJsonWebToken(acesso.GetProperty("token").GetString());
        Assert.Equal(usuario.Id.ToString(), token.Subject);
    }

    // Os espaços do começo é que provam a normalização: o SQL Server já ignora os do fim e as maiúsculas ao comparar.
    [Fact]
    public async Task Email_com_maiusculas_e_espacos_nas_pontas_entra()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await GravarUsuarioAsync(api.Conexao);

        var resposta = await EntrarAsync(cliente, "  BRUNO@Empresa.com  ", Senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Email_inexistente_e_senha_errada_devolvem_a_mesma_resposta_401()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await GravarUsuarioAsync(api.Conexao);

        var emailInexistente = await EntrarAsync(cliente, "ninguem@empresa.com", Senha);
        var senhaErrada = await EntrarAsync(cliente, EmailDoBruno, "outra-senha");

        await AssertLoginIncorretoAsync(emailInexistente);
        await AssertLoginIncorretoAsync(senhaErrada);

        // O corpo inteiro, e não só a mensagem, porque qualquer diferença revelaria se o e-mail existe (RF-02).
        Assert.Equal(await LerCorpoSemTraceIdAsync(emailInexistente), await LerCorpoSemTraceIdAsync(senhaErrada));
    }

    // Com a senha certa do Bruno, para provar que o formato é recusado antes de procurar a pessoa. O segundo contém o e-mail
    // dele, e um login que extraísse o endereço o deixaria entrar.
    [Theory]
    [InlineData("ana")]
    [InlineData("Bruno <bruno@empresa.com>")]
    public async Task Email_com_formato_invalido_devolve_a_mesma_resposta_da_senha_errada(string email)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await GravarUsuarioAsync(api.Conexao);

        var formatoInvalido = await EntrarAsync(cliente, email, Senha);
        var senhaErrada = await EntrarAsync(cliente, EmailDoBruno, "outra-senha");

        await AssertLoginIncorretoAsync(formatoInvalido);
        Assert.Equal(await LerCorpoSemTraceIdAsync(senhaErrada), await LerCorpoSemTraceIdAsync(formatoInvalido));
    }

    // O limite de tamanho é do cadastro. Aqui, a senha curta é só uma senha errada, e a certa vale como foi escolhida, com os
    // espaços e as maiúsculas.
    [Theory]
    [InlineData("abc")]
    [InlineData("   ")]
    [InlineData("exemplo@123")]
    [InlineData(" Exemplo@123 ")]
    public async Task Senha_diferente_da_cadastrada_devolve_401(string senha)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await GravarUsuarioAsync(api.Conexao);

        await AssertLoginIncorretoAsync(await EntrarAsync(cliente, EmailDoBruno, senha));
    }

    [Theory]
    [InlineData("""{ "senha": "Exemplo@123" }""", "email", "O e-mail é obrigatório.")]
    [InlineData("""{ "email": null, "senha": "Exemplo@123" }""", "email", "O e-mail é obrigatório.")]
    [InlineData("""{ "email": "   ", "senha": "Exemplo@123" }""", "email", "O e-mail é obrigatório.")]
    [InlineData("""{ "email": "bruno@empresa.com" }""", "senha", "A senha é obrigatória.")]
    [InlineData("""{ "email": "bruno@empresa.com", "senha": null }""", "senha", "A senha é obrigatória.")]
    public async Task Campo_ausente_devolve_400(string json, string campo, string mensagem)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        using var corpo = new StringContent(json, Encoding.UTF8, "application/json");

        var resposta = await cliente.PostAsync("/api/auth/login", corpo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var problema = await resposta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        var erro = Assert.Single(problema!.Errors);
        Assert.Equal(campo, erro.Key);
        Assert.Equal([mensagem], erro.Value);
    }

    [Fact]
    public async Task Os_usuarios_de_exemplo_entram_cada_um_com_o_seu_perfil()
    {
        await using var api = ApiComBanco.Criar("Development", await SqlServerDeTeste.ReservarBancoAsync());
        using var cliente = api.CreateClient();

        Assert.Equal("Cliente", await EntrarComoExemploAsync(cliente, "bruno@empresa.com"));
        Assert.Equal("Agente", await EntrarComoExemploAsync(cliente, "ana@empresa.com"));
        Assert.Equal("Admin", await EntrarComoExemploAsync(cliente, "carla@empresa.com"));
    }

    private static Task<HttpResponseMessage> EntrarAsync(HttpClient cliente, string email, string senha) =>
        cliente.PostAsJsonAsync("/api/auth/login", new { email, senha });

    private static async Task<string?> EntrarComoExemploAsync(HttpClient cliente, string email)
    {
        var resposta = await EntrarAsync(cliente, email, CargaDeDesenvolvimento.SenhaDeExemplo);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var acesso = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        return acesso.GetProperty("perfil").GetString();
    }

    private static async Task<Usuario> GravarUsuarioAsync(string conexao)
    {
        var usuario = Usuario.Criar(
            "Bruno Lima", Email.Criar(EmailDoBruno), new HashDeSenha().Gerar(Senha), Perfil.Cliente);

        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();

        return usuario;
    }

    private static async Task AssertLoginIncorretoAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(401, problema?.Status);
        Assert.Equal("E-mail ou senha incorretos.", problema?.Detail);
    }

    private static async Task<string> LerCorpoSemTraceIdAsync(HttpResponseMessage resposta)
    {
        var corpo = JsonNode.Parse(await resposta.Content.ReadAsStringAsync())!.AsObject();

        // Muda a cada requisição, e não diz nada sobre o motivo da recusa.
        corpo.Remove("traceId");

        return corpo.ToJsonString();
    }
}
