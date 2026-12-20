using System.Net.Http.Json;
using System.Text.Json;

namespace DeskFlow.IntegrationTests;

public class PersistenciaTests
{
    [Fact]
    public async Task Chamado_aberto_numa_api_aparece_em_outra_que_sobe_depois_com_o_mesmo_banco()
    {
        await using var primeira = await ApiDeTeste.CriarAsync();
        using var clienteDaPrimeira = primeira.CreateClient();
        await ChamadoDeTeste.AbrirAsync(clienteDaPrimeira, ChamadoDeTeste.Pedido);

        // Criar a fábrica não inicia a API. Quem inicia é o cliente, e por isso ela sobe só depois da abertura.
        await using var segunda = new ApiDeTeste(primeira.Conexao, primeira.Ana);
        using var clienteDaSegunda = segunda.CreateClient();
        var chamado = await clienteDaSegunda.GetFromJsonAsync<JsonElement>("/api/tickets/1");

        Assert.Equal("Nota fiscal rejeitada", chamado.GetProperty("titulo").GetString());
    }
}
