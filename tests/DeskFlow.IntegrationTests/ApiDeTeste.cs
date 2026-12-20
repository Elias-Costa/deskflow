using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DeskFlow.IntegrationTests;

// Cada teste cria a sua: os chamados ficam na memória da API, e uma compartilhada misturaria os de um teste com os de outro.
public sealed class ApiDeTeste : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset Agora = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);

    public RelogioDeTeste Relogio { get; } = new(Agora);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // O padrão seria Development, em que a API lê os user-secrets e prepara o banco ao iniciar: os testes mexeriam no
        // banco de desenvolvimento de quem os roda.
        builder.UseEnvironment("Testes");

        // Roda depois do Program.cs, e entre dois registros do mesmo tipo vale o último.
        builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(Relogio));
    }
}
