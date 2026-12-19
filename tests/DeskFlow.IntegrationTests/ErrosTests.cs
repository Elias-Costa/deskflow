using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DeskFlow.IntegrationTests;

public class ErrosTests
{
    [Fact]
    public async Task Rota_inexistente_devolve_404_em_problem_details()
    {
        await using var api = new WebApplicationFactory<Program>();
        using var cliente = api.CreateClient();

        var resposta = await cliente.GetAsync("/api/rota-que-nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(404, problema?.Status);
    }
}
