using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DeskFlow.IntegrationTests;

public static class ChamadoDeTeste
{
    // Os testes leem o JSON cru, e não o DTO, porque os nomes dos campos e dos enums fazem parte do contrato.
    public static readonly object Pedido = new
    {
        titulo = "Nota fiscal rejeitada",
        descricao = "A venda de sementes não gera a nota.",
        prioridade = "Alta",
        modulo = "Fiscal",
    };

    public static async Task<JsonElement> AbrirAsync(HttpClient cliente, object pedido)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/tickets", pedido);

        // Sem esta conferência, um erro da API apareceria como campo ausente no JSON, e não como a falha que é.
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }
}
