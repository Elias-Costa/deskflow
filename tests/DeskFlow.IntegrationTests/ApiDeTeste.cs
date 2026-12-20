using System.Net.Http.Headers;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Seguranca;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DeskFlow.IntegrationTests;

// Cada teste cria a sua, com um banco só dela: um banco compartilhado misturaria os chamados de um teste com os de outro.
public sealed class ApiDeTeste(string conexao, Usuario ana) : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset Agora = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);

    // Não protege nada: só existe para a API iniciar sem os user-secrets, que o CI não tem.
    public const string ChaveDoToken = "chave-so-de-teste-com-mais-de-32-caracteres";

    public const string EmissorDoToken = "emissor-de-teste";
    public const string AudienciaDoToken = "audiencia-de-teste";

    public string Conexao { get; } = conexao;

    // A pessoa que já entrou em todo cliente criado pela API dos testes.
    public Usuario Ana { get; } = ana;

    public RelogioDeTeste Relogio { get; } = new(Agora);

    // Fora do construtor porque preparar o banco é assíncrono, e esperar por ele ali prenderia a thread.
    public static async Task<ApiDeTeste> CriarAsync()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();

        // Os chamados abertos pela API apontam para a Ana, e a chave estrangeira exige que ela exista.
        var ana = await GravarUsuarioAsync(conexao, "Ana Souza", "ana@empresa.com", Perfil.Agente);

        return new ApiDeTeste(conexao, ana);
    }

    public Task<Usuario> GravarUsuarioAsync(string nome, string email, Perfil perfil) =>
        GravarUsuarioAsync(Conexao, nome, email, perfil);

    // Troca a pessoa do cliente. Serve também para a mesma pessoa entrar de novo, quando o teste muda a hora e o token dela
    // deixa de valer.
    public void Entrar(HttpClient cliente, Usuario usuario)
    {
        // O mesmo gerador que o login usa, mas criado aqui: pedi-lo aos serviços da API iniciaria um servidor a mais nos
        // testes que usam o WithWebHostBuilder.
        var opcoes = new JwtOptions { Chave = ChaveDoToken, Emissor = EmissorDoToken, Audiencia = AudienciaDoToken };
        var token = new GeradorDeToken(Options.Create(opcoes), Relogio).Gerar(usuario);

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);

        Entrar(client, Ana);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // O padrão seria Development, em que a API lê os user-secrets e prepara o banco ao iniciar: os usuários de exemplo
        // entrariam no banco de cada teste.
        builder.UseEnvironment("Testes");
        builder.UseSetting("ConnectionStrings:Default", Conexao);
        builder.UseSetting("Jwt:Chave", ChaveDoToken);
        builder.UseSetting("Jwt:Emissor", EmissorDoToken);
        builder.UseSetting("Jwt:Audiencia", AudienciaDoToken);

        // Roda depois do Program.cs, e entre dois registros do mesmo tipo vale o último.
        builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(Relogio));
    }

    // Recebe a conexão porque a Ana é gravada antes de existir uma ApiDeTeste.
    private static async Task<Usuario> GravarUsuarioAsync(string conexao, string nome, string email, Perfil perfil)
    {
        var usuario = Usuario.Criar(nome, Email.Criar(email), "hash-de-exemplo", perfil);

        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();

        return usuario;
    }
}
