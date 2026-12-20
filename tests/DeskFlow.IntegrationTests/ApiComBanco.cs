using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DeskFlow.IntegrationTests;

// Para os testes em que o ambiente importa. A conexão é obrigatória porque, em Development, a API aplica as migrations ao
// iniciar e, sem ela, usaria a dos user-secrets: o teste mexeria no banco de desenvolvimento de quem o roda.
public static class ApiComBanco
{
    public static WebApplicationFactory<Program> Criar(string ambiente, string conexao) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment(ambiente)
            .UseSetting("ConnectionStrings:Default", conexao)
            .UseSetting("Jwt:Chave", ApiDeTeste.ChaveDoToken));
}
