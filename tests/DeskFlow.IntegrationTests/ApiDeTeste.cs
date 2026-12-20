using DeskFlow.Api.Usuarios;
using DeskFlow.Domain.Usuarios;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DeskFlow.IntegrationTests;

// Cada teste cria a sua, com um banco só dela: um banco compartilhado misturaria os chamados de um teste com os de outro.
public sealed class ApiDeTeste(string conexao, Usuario ana) : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset Agora = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);

    // Não protege nada: só existe para a API iniciar sem os user-secrets, que o CI não tem.
    public const string ChaveDoToken = "chave-so-de-teste-com-mais-de-32-caracteres";

    public string Conexao { get; } = conexao;

    // A pessoa em nome de quem a API atende toda requisição dos testes.
    public Usuario Ana { get; } = ana;

    public RelogioDeTeste Relogio { get; } = new(Agora);

    // Fora do construtor porque preparar o banco é assíncrono, e esperar por ele ali prenderia a thread.
    public static async Task<ApiDeTeste> CriarAsync()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var ana = await GravarAnaAsync(conexao);

        return new ApiDeTeste(conexao, ana);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // O padrão seria Development, em que a API lê os user-secrets e prepara o banco ao iniciar: os usuários de exemplo
        // entrariam no banco de cada teste.
        builder.UseEnvironment("Testes");
        builder.UseSetting("ConnectionStrings:Default", Conexao);
        builder.UseSetting("Jwt:Chave", ChaveDoToken);

        // Roda depois do Program.cs, e entre dois registros do mesmo tipo vale o último.
        builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(Relogio));
    }

    // Os chamados abertos pela API apontam para a Ana, e a chave estrangeira exige que ela exista.
    private static async Task<Usuario> GravarAnaAsync(string conexao)
    {
        var usuarioFixo = new UsuarioFixo();
        var ana = Usuario.Criar(usuarioFixo.Nome, "ana@empresa.com", "hash-de-exemplo", Perfil.Agente);

        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        // Provisório, enquanto não há login: o Criar sempre sorteia um Id, e a troca é feita pelo EF Core para que o
        // domínio não ganhe um jeito de escolhê-lo.
        contexto.Entry(ana).Property(usuario => usuario.Id).CurrentValue = usuarioFixo.Id;

        contexto.Usuarios.Add(ana);
        await contexto.SaveChangesAsync();

        return ana;
    }
}
