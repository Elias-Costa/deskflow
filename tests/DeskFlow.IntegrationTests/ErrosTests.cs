using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DeskFlow.IntegrationTests;

public class ErrosTests
{
    [Fact]
    public async Task Rota_inexistente_devolve_404_em_problem_details()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var resposta = await cliente.GetAsync("/api/rota-que-nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(404, problema?.Status);
    }

    [Fact]
    public async Task Erro_inesperado_devolve_500_sem_a_mensagem_da_excecao()
    {
        await using var api = await CriarApiQueFalhaAsync(new LogDeTeste());
        using var cliente = api.CreateClient();

        var resposta = await cliente.PostAsJsonAsync("/api/tickets", ChamadoDeTeste.Pedido);

        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(500, problema?.Status);
        Assert.Equal("Ocorreu um erro inesperado. Tente novamente mais tarde.", problema?.Detail);

        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.DoesNotContain(RelogioQuebrado.Mensagem, corpo);
        Assert.DoesNotContain(nameof(InvalidOperationException), corpo);
    }

    [Fact]
    public async Task Erro_inesperado_aparece_uma_vez_no_log()
    {
        var log = new LogDeTeste();
        await using var api = await CriarApiQueFalhaAsync(log);
        using var cliente = api.CreateClient();

        await cliente.PostAsJsonAsync("/api/tickets", ChamadoDeTeste.Pedido);

        var erro = Assert.Single(log.Erros);
        Assert.Equal(RelogioQuebrado.Mensagem, erro.Message);
    }

    [Fact]
    public async Task Corpo_acima_do_limite_devolve_413_e_nao_aparece_como_erro_no_log()
    {
        var log = new LogDeTeste();
        await using var api = (await ApiDeTeste.CriarAsync()).WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(log)));

        // Quem aplica o limite é o Kestrel, e o servidor em memória dos testes passaria qualquer tamanho.
        // O limite é baixo para que o teste não precise enviar 30 MB.
        api.UseKestrel(options =>
        {
            options.Listen(IPAddress.Loopback, port: 0);
            options.Limits.MaxRequestBodySize = 10;
        });
        using var cliente = api.CreateClient();

        var resposta = await cliente.PostAsJsonAsync("/api/tickets", ChamadoDeTeste.Pedido);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(413, problema?.Status);
        Assert.Equal("Os dados enviados passam do tamanho máximo permitido.", problema?.Detail);

        Assert.Empty(log.Erros);
    }

    private static async Task<WebApplicationFactory<Program>> CriarApiQueFalhaAsync(LogDeTeste log) =>
        (await ApiDeTeste.CriarAsync()).WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(new RelogioQuebrado());
                services.AddSingleton<ILoggerProvider>(log);
            }));
}
