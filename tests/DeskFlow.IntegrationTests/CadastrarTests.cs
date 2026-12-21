using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Seguranca;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DeskFlow.IntegrationTests;

public class CadastrarTests
{
    private const string Nome = "Diego Rocha";
    private const string EmailDoDiego = "diego@empresa.com";
    private const string Senha = "Exemplo@123";

    private const string TamanhoDoNome = "O nome deve ter até 100 caracteres.";
    private const string TamanhoDoEmail = "O e-mail deve ter até 200 caracteres.";
    private const string EmailInvalido = "O e-mail informado não é válido.";
    private const string TamanhoDaSenha = "A senha deve ter de 8 a 100 caracteres.";

    [Fact]
    public async Task Cadastro_devolve_o_token_o_id_o_nome_e_o_perfil()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var acesso = await CadastrarComSucessoAsync(cliente, CriarPedido());

        Assert.Equal(Nome, acesso.GetProperty("nome").GetString());
        Assert.Equal("Cliente", acesso.GetProperty("perfil").GetString());

        // A lista inteira de campos, para que o hash da senha não passe a sair sem ninguém notar (RNF-13).
        Assert.Equal(["id", "nome", "perfil", "token"], acesso.EnumerateObject().Select(campo => campo.Name).Order());

        var usuario = await LerUsuarioAsync(api.Conexao, EmailDoDiego);
        Assert.Equal(usuario.Id, acesso.GetProperty("id").GetGuid());

        var token = new JsonWebTokenHandler().ReadJsonWebToken(acesso.GetProperty("token").GetString());
        Assert.Equal(usuario.Id.ToString(), token.Subject);
    }

    [Fact]
    public async Task Quem_se_cadastra_consegue_entrar_em_seguida()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await CadastrarComSucessoAsync(cliente, CriarPedido());

        var resposta = await EntrarAsync(cliente, EmailDoDiego, Senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Guarda_a_senha_so_como_hash()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        await CadastrarComSucessoAsync(cliente, CriarPedido());

        var usuario = await LerUsuarioAsync(api.Conexao, EmailDoDiego);
        Assert.DoesNotContain(Senha, usuario.SenhaHash);
        Assert.True(new HashDeSenha().Conferir(Senha, usuario.SenhaHash));
    }

    [Fact]
    public async Task Ignora_o_perfil_enviado_no_corpo()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var acesso = await CadastrarComSucessoAsync(cliente, CriarPedido("perfil", "Admin"));

        Assert.Equal("Cliente", acesso.GetProperty("perfil").GetString());

        // Nos três lugares, porque quem decide o que a pessoa pode fazer é o token, e o próximo sai do que está no banco.
        var token = new JsonWebTokenHandler().ReadJsonWebToken(acesso.GetProperty("token").GetString());
        Assert.Equal("Cliente", token.GetClaim("role").Value);
        Assert.Equal(Perfil.Cliente, (await LerUsuarioAsync(api.Conexao, EmailDoDiego)).Perfil);
    }

    [Fact]
    public async Task Nome_e_email_sao_guardados_sem_os_espacos_das_pontas_e_o_email_em_minusculas()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var pedido = CriarPedido("nome", $"  {Nome}  ");
        pedido["email"] = "  DIEGO@Empresa.com  ";

        await CadastrarComSucessoAsync(cliente, pedido);

        var usuario = await LerUsuarioAsync(api.Conexao, EmailDoDiego);
        Assert.Equal(Nome, usuario.Nome);
        Assert.Equal(EmailDoDiego, usuario.Email.Valor);
    }

    // Os espaços das pontas não contam para o limite do nome e do e-mail, porque não são guardados.
    [Fact]
    public async Task Aceita_nome_com_100_caracteres_e_email_com_200()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var nome = new string('a', 100);
        var email = CriarEmail(200);
        var pedido = CriarPedido("nome", $"  {nome}  ");
        pedido["email"] = $"  {email}  ";

        await CadastrarComSucessoAsync(cliente, pedido);

        Assert.Equal(nome, (await LerUsuarioAsync(api.Conexao, email)).Nome);
    }

    [Fact]
    public async Task Recusa_nome_com_101_caracteres()
    {
        AssertErroUnico(await LerErrosAsync(CriarPedido("nome", new string('a', 101))), "nome", TamanhoDoNome);
    }

    [Fact]
    public async Task Recusa_email_com_201_caracteres()
    {
        AssertErroUnico(await LerErrosAsync(CriarPedido("email", CriarEmail(201))), "email", TamanhoDoEmail);
    }

    [Fact]
    public async Task Recusa_email_sem_arroba()
    {
        AssertErroUnico(await LerErrosAsync(CriarPedido("email", "diego.empresa.com")), "email", EmailInvalido);
    }

    [Fact]
    public async Task Recusa_email_que_nao_e_so_o_endereco()
    {
        AssertErroUnico(await LerErrosAsync(CriarPedido("email", "Diego <diego@empresa.com>")), "email", EmailInvalido);
    }

    [Fact]
    public async Task Devolve_o_erro_de_cada_campo_na_mesma_resposta()
    {
        var pedido = CriarPedido("email", "Diego <diego@empresa.com>");
        pedido["nome"] = new string('a', 101);
        pedido["senha"] = new string('a', 7);

        var erros = await LerErrosAsync(pedido);

        Assert.Equal(["email", "nome", "senha"], erros.Keys.Order());
        Assert.Equal([EmailInvalido], erros["email"]);
        Assert.Equal([TamanhoDoNome], erros["nome"]);
        Assert.Equal([TamanhoDaSenha], erros["senha"]);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(100)]
    public async Task Aceita_senha_nos_limites(int tamanho)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        await CadastrarComSucessoAsync(cliente, CriarPedido("senha", new string('a', tamanho)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(101)]
    public async Task Recusa_senha_fora_dos_limites(int tamanho)
    {
        AssertErroUnico(await LerErrosAsync(CriarPedido("senha", new string('a', tamanho))), "senha", TamanhoDaSenha);
    }

    // Com os espaços, a primeira tem 8 caracteres, e sem eles, 6: só é aceita se todos contarem.
    [Theory]
    [InlineData(" abc123 ")]
    [InlineData("        ")]
    public async Task A_senha_vale_como_foi_digitada_com_os_espacos_das_pontas(string senha)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await CadastrarComSucessoAsync(cliente, CriarPedido("senha", senha));

        var comEspacos = await EntrarAsync(cliente, EmailDoDiego, senha);
        var semEspacos = await EntrarAsync(cliente, EmailDoDiego, senha.Trim());

        Assert.Equal(HttpStatusCode.OK, comEspacos.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, semEspacos.StatusCode);
    }

    [Theory]
    [InlineData("nome", "O nome é obrigatório.")]
    [InlineData("email", "O e-mail é obrigatório.")]
    [InlineData("senha", "A senha é obrigatória.")]
    public async Task Recusa_campo_ausente_ou_nulo(string campo, string mensagem)
    {
        var semOCampo = CriarPedido();
        semOCampo.Remove(campo);

        AssertErroUnico(await LerErrosAsync(semOCampo), campo, mensagem);
        AssertErroUnico(await LerErrosAsync(CriarPedido(campo, null)), campo, mensagem);
    }

    [Theory]
    [InlineData("nome", "O nome é obrigatório.")]
    [InlineData("email", "O e-mail é obrigatório.")]
    public async Task Recusa_nome_ou_email_so_com_espacos(string campo, string mensagem)
    {
        var erros = await LerErrosAsync(CriarPedido(campo, "   "));

        Assert.Equal([campo], erros.Keys);
        Assert.Contains(mensagem, erros[campo]);
    }

    // O e-mail vazio também não tem formato válido, mas o erro é um só, e a pessoa precisa ler só que o campo falta.
    [Fact]
    public async Task Email_so_com_espacos_recebe_so_a_mensagem_de_obrigatorio()
    {
        AssertErroUnico(await LerErrosAsync(CriarPedido("email", "   ")), "email", "O e-mail é obrigatório.");
    }

    [Theory]
    [InlineData(EmailDoDiego)]
    [InlineData("DIEGO@Empresa.com")]
    public async Task Email_ja_cadastrado_devolve_409(string emailRepetido)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await CadastrarComSucessoAsync(cliente, CriarPedido());

        var resposta = await CadastrarAsync(cliente, CriarPedido("email", emailRepetido));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(409, problema?.Status);
        Assert.Equal("Este e-mail já está cadastrado.", problema?.Detail);
    }

    // O cálculo do hash, entre a consulta e a gravação, dá tempo para vários passarem juntos pela consulta. Quem decide
    // entre eles é o índice único do banco (RN-08).
    [Fact]
    public async Task Em_cadastros_simultaneos_com_o_mesmo_email_so_um_e_aceito()
    {
        const int quantidade = 20;
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var respostas = await Task.WhenAll(
            Enumerable.Range(0, quantidade).Select(_ => CadastrarAsync(cliente, CriarPedido())));

        Assert.Single(respostas, resposta => resposta.StatusCode == HttpStatusCode.OK);
        Assert.Equal(quantidade - 1, respostas.Count(resposta => resposta.StatusCode == HttpStatusCode.Conflict));
    }

    // Só o e-mail repetido é 409. Qualquer outra recusa do banco é defeito do sistema, e responder que o e-mail já existe o
    // esconderia.
    [Fact]
    public async Task Outra_recusa_do_banco_devolve_500_e_nao_409()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await using var contexto = SqlServerDeTeste.CriarContexto(api.Conexao);
        await contexto.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Usuarios ADD CONSTRAINT RecusaDeTeste CHECK (Perfil <> 'Cliente')");

        var resposta = await CadastrarAsync(cliente, CriarPedido());

        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
    }

    [Fact]
    public async Task Senha_hash_e_token_nao_aparecem_no_log_do_cadastro_nem_do_login()
    {
        const string senhaCurta = "curta#1";
        const string senhaErrada = "senha-errada";
        var log = new LogDeTeste();
        await using var api = await ApiDeTeste.CriarAsync();
        await using var apiComLog = api.WithWebHostBuilder(builder => builder
            .ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(log))

            // Tudo, e não só o que o appsettings.json deixa passar: alguém pode baixar o nível para investigar um problema.
            .ConfigureLogging(logging => logging.AddFilter<LogDeTeste>(category: null, LogLevel.Trace)));
        using var cliente = apiComLog.CreateClient();

        // Os caminhos que dão certo e os que falham, porque cada um escreve mensagens diferentes.
        var cadastro = await CadastrarComSucessoAsync(cliente, CriarPedido());
        await CadastrarAsync(cliente, CriarPedido());
        await CadastrarAsync(cliente, CriarPedido("senha", senhaCurta));
        await EntrarAsync(cliente, EmailDoDiego, senhaErrada);
        var login = await (await EntrarAsync(cliente, EmailDoDiego, Senha)).Content.ReadFromJsonAsync<JsonElement>();

        string[] segredos =
        [
            Senha,
            senhaCurta,
            senhaErrada,
            (await LerUsuarioAsync(api.Conexao, EmailDoDiego)).SenhaHash,
            cadastro.GetProperty("token").GetString()!,
            login.GetProperty("token").GetString()!,
        ];

        // O ASP.NET Core escreve os dados recebidos só no nível Trace. Sem esta conferência, o teste passaria também com um
        // log que não guardou nada.
        Assert.Contains(log.Mensagens, mensagem => mensagem.Contains("CadastrarRequest"));
        Assert.All(segredos, segredo =>
            Assert.DoesNotContain(log.Mensagens, mensagem => mensagem.Contains(segredo)));
    }

    private static JsonObject CriarPedido() => new()
    {
        ["nome"] = Nome,
        ["email"] = EmailDoDiego,
        ["senha"] = Senha,
    };

    private static JsonObject CriarPedido(string campo, string? valor)
    {
        var pedido = CriarPedido();
        pedido[campo] = valor;

        return pedido;
    }

    private static string CriarEmail(int tamanho) => "@empresa.com".PadLeft(tamanho, 'a');

    private static Task<HttpResponseMessage> CadastrarAsync(HttpClient cliente, JsonObject pedido) =>
        cliente.PostAsJsonAsync("/api/auth/registrar", pedido);

    private static async Task<JsonElement> CadastrarComSucessoAsync(HttpClient cliente, JsonObject pedido)
    {
        var resposta = await CadastrarAsync(cliente, pedido);

        // Sem esta conferência, um erro da API apareceria como campo ausente no JSON, e não como a falha que é.
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<HttpResponseMessage> EntrarAsync(HttpClient cliente, string email, string senha) =>
        cliente.PostAsJsonAsync("/api/auth/login", new { email, senha });

    private static async Task<Usuario> LerUsuarioAsync(string conexao, string endereco)
    {
        var email = Email.Criar(endereco);

        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        return await contexto.Usuarios.SingleAsync(usuario => usuario.Email == email);
    }

    private static async Task<Dictionary<string, string[]>> LerErrosAsync(JsonObject pedido)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var resposta = await CadastrarAsync(cliente, pedido);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        return problema.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
    }

    private static void AssertErroUnico(Dictionary<string, string[]> erros, string chave, string mensagem)
    {
        var erro = Assert.Single(erros);
        Assert.Equal(chave, erro.Key);
        Assert.Equal([mensagem], erro.Value);
    }
}
