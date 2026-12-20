using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DeskFlow.IntegrationTests;

public class ValidarAberturaTests
{
    private const string TamanhoDoTitulo = "O título deve ter de 5 a 120 caracteres.";
    private const string TamanhoDaDescricao = "A descrição deve ter até 4000 caracteres.";
    private const string ValorInvalido = "O valor informado não é válido.";

    [Theory]
    [InlineData(5)]
    [InlineData(120)]
    public async Task Aceita_titulo_nos_limites(int tamanho)
    {
        var titulo = new string('a', tamanho);

        var chamado = await AbrirAsync(CriarPedido("titulo", titulo));

        Assert.Equal(titulo, chamado.GetProperty("titulo").GetString());
    }

    [Theory]
    [InlineData(4)]
    [InlineData(121)]
    public async Task Recusa_titulo_fora_dos_limites(int tamanho)
    {
        var erros = await LerErrosAsync(CriarPedido("titulo", new string('a', tamanho)));

        AssertErroUnico(erros, "titulo", TamanhoDoTitulo);
    }

    [Fact]
    public async Task Aceita_descricao_com_4000_caracteres()
    {
        var descricao = new string('a', 4000);

        var chamado = await AbrirAsync(CriarPedido("descricao", descricao));

        Assert.Equal(descricao, chamado.GetProperty("descricao").GetString());
    }

    [Fact]
    public async Task Recusa_descricao_com_4001_caracteres()
    {
        var erros = await LerErrosAsync(CriarPedido("descricao", new string('a', 4001)));

        AssertErroUnico(erros, "descricao", TamanhoDaDescricao);
    }

    [Fact]
    public async Task Espacos_das_pontas_nao_completam_o_minimo_do_titulo()
    {
        var erros = await LerErrosAsync(CriarPedido("titulo", "  ab  "));

        AssertErroUnico(erros, "titulo", TamanhoDoTitulo);
    }

    [Theory]
    [InlineData("titulo", 120)]
    [InlineData("descricao", 4000)]
    public async Task Espacos_das_pontas_nao_contam_para_o_maximo(string campo, int maximo)
    {
        var texto = new string('a', maximo);

        var chamado = await AbrirAsync(CriarPedido(campo, $"  {texto}  "));

        Assert.Equal(texto, chamado.GetProperty(campo).GetString());
    }

    [Theory]
    [InlineData("titulo", "O título é obrigatório.")]
    [InlineData("descricao", "A descrição é obrigatória.")]
    public async Task Recusa_texto_so_com_espacos(string campo, string mensagem)
    {
        var erros = await LerErrosAsync(CriarPedido(campo, "      "));

        Assert.Equal([campo], erros.Keys);
        Assert.Contains(mensagem, erros[campo]);
    }

    [Theory]
    [InlineData("titulo", "O título é obrigatório.")]
    [InlineData("descricao", "A descrição é obrigatória.")]
    [InlineData("prioridade", "A prioridade é obrigatória.")]
    [InlineData("modulo", "O módulo é obrigatório.")]
    public async Task Recusa_campo_ausente_ou_nulo(string campo, string mensagem)
    {
        var semOCampo = CriarPedido(campo, null);
        semOCampo.Remove(campo);

        AssertErroUnico(await LerErrosAsync(semOCampo), campo, mensagem);
        AssertErroUnico(await LerErrosAsync(CriarPedido(campo, null)), campo, mensagem);
    }

    [Fact]
    public async Task Titulo_e_descricao_errados_aparecem_na_mesma_resposta()
    {
        var pedido = CriarPedido("titulo", "abc");
        pedido["descricao"] = new string('a', 4001);

        var erros = await LerErrosAsync(pedido);

        Assert.Equal(2, erros.Count);
        Assert.Equal([TamanhoDoTitulo], erros["titulo"]);
        Assert.Equal([TamanhoDaDescricao], erros["descricao"]);
    }

    [Theory]
    [InlineData("prioridade", "Urgente")]
    [InlineData("modulo", "Compras")]
    public async Task Opcao_desconhecida_falha_antes_da_validacao_dos_outros_campos(string campo, string valor)
    {
        var pedido = CriarPedido(campo, valor);
        pedido["titulo"] = "abc";

        var erros = await LerErrosAsync(pedido);

        AssertErroUnico(erros, $"$.{campo}", ValorInvalido);
    }

    [Theory]
    [InlineData("""{ "titulo": 123 }""", "$.titulo")]
    [InlineData("""{ "titulo": """, "$.titulo")]
    [InlineData("[]", "$")]
    public async Task Json_que_nao_pode_ser_lido_nao_revela_detalhes_do_codigo(string json, string chave)
    {
        // Compara a lista inteira de erros: o texto padrão do .NET traria o nome da classe que recebe os dados.
        AssertErroUnico(await LerErrosAsync(json), chave, ValorInvalido);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task Recusa_requisicao_sem_dados(string json)
    {
        AssertErroUnico(await LerErrosAsync(json), "", "Os dados da requisição são obrigatórios.");
    }

    private static JsonObject CriarPedido(string campo, string? valor)
    {
        var pedido = JsonSerializer.SerializeToNode(ChamadoDeTeste.Pedido)!.AsObject();
        pedido[campo] = valor;

        return pedido;
    }

    private static async Task<JsonElement> AbrirAsync(JsonObject pedido)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        return await ChamadoDeTeste.AbrirAsync(cliente, pedido);
    }

    private static Task<Dictionary<string, string[]>> LerErrosAsync(JsonObject pedido) =>
        LerErrosAsync(pedido.ToJsonString());

    private static async Task<Dictionary<string, string[]>> LerErrosAsync(string json)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        using var corpo = new StringContent(json, Encoding.UTF8, "application/json");

        var resposta = await cliente.PostAsync("/api/tickets", corpo);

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
