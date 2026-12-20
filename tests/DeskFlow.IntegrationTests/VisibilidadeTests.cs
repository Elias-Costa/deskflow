using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeskFlow.Domain.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.IntegrationTests;

// O Bruno e o Diego são clientes, e nenhum dos dois pode saber dos chamados do outro (RN-07).
public class VisibilidadeTests
{
    private const int NumeroInexistente = 99;

    [Fact]
    public async Task Ver_e_comentar_o_chamado_alheio_devolvem_o_mesmo_404_do_inexistente()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var bruno = await GravarBrunoAsync(api);
        api.Entrar(cliente, bruno);
        var alheio = await AbrirAsync(cliente);
        api.Entrar(cliente, await GravarDiegoAsync(api));

        await AssertNaoEncontradoAsync(await DetalharAsync(cliente, alheio));
        await AssertNaoEncontradoAsync(await DetalharAsync(cliente, NumeroInexistente));
        await AssertNaoEncontradoAsync(await ComentarAsync(cliente, alheio));
        await AssertNaoEncontradoAsync(await ComentarAsync(cliente, NumeroInexistente));

        api.Entrar(cliente, bruno);
        await AssertQuantidadeDeComentariosAsync(cliente, alheio, quantidade: 0);
    }

    // Num chamado fechado, o domínio recusa o comentário com 422. Se essa resposta chegasse ao Diego, ele saberia que o
    // chamado existe.
    [Fact]
    public async Task O_chamado_alheio_fechado_tambem_devolve_404()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        api.Entrar(cliente, await GravarBrunoAsync(api));
        var alheio = await AbrirAsync(cliente);
        api.Entrar(cliente, api.Ana);
        var fechar = await cliente.PatchAsJsonAsync($"/api/tickets/{alheio}/status", new { status = "Fechado" });
        Assert.Equal(HttpStatusCode.NoContent, fechar.StatusCode);
        api.Entrar(cliente, await GravarDiegoAsync(api));

        await AssertNaoEncontradoAsync(await DetalharAsync(cliente, alheio));
        await AssertNaoEncontradoAsync(await ComentarAsync(cliente, alheio));
    }

    [Fact]
    public async Task O_cliente_ve_e_comenta_o_proprio_chamado()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        api.Entrar(cliente, await GravarBrunoAsync(api));
        var proprio = await AbrirAsync(cliente);

        var comentar = await ComentarAsync(cliente, proprio);

        Assert.Equal(HttpStatusCode.Created, comentar.StatusCode);
        await AssertQuantidadeDeComentariosAsync(cliente, proprio, quantidade: 1);
    }

    [Theory]
    [InlineData(Perfil.Agente)]
    [InlineData(Perfil.Admin)]
    public async Task Agente_e_admin_veem_e_comentam_os_chamados_de_todos(Perfil perfil)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        api.Entrar(cliente, await GravarBrunoAsync(api));
        var doBruno = await AbrirAsync(cliente);
        api.Entrar(cliente, await GravarDiegoAsync(api));
        var doDiego = await AbrirAsync(cliente);
        api.Entrar(cliente, await api.GravarUsuarioAsync("Carla Mendes", "carla@empresa.com", perfil));

        var lista = await ListarAsync(cliente);

        Assert.Equal([doBruno, doDiego], LerNumeros(lista));

        foreach (var numero in new[] { doBruno, doDiego })
        {
            var comentar = await ComentarAsync(cliente, numero);

            Assert.Equal(HttpStatusCode.Created, comentar.StatusCode);
            await AssertQuantidadeDeComentariosAsync(cliente, numero, quantidade: 1);
        }
    }

    // Os totais também são conferidos porque, contando os chamados de todos, eles revelariam quantos são os dos outros.
    [Theory]
    [InlineData("", new[] { 3, 4 }, 2, 1)]
    [InlineData("?status=EmAtendimento", new[] { 3 }, 1, 1)]
    [InlineData("?prioridade=Alta", new[] { 3 }, 1, 1)]
    [InlineData("?modulo=Fiscal", new[] { 3 }, 1, 1)]
    [InlineData("?somenteAtrasados=true", new[] { 3 }, 1, 1)]
    [InlineData("?busca=nota", new[] { 3 }, 1, 1)]
    [InlineData("?busca=contou", new[] { 4 }, 1, 1)]
    [InlineData("?tamanhoPagina=1&pagina=2", new[] { 4 }, 2, 2)]
    [InlineData("?tamanhoPagina=1&pagina=3", new int[0], 2, 2)]
    public async Task A_lista_do_cliente_so_considera_os_chamados_dele(
        string parametros, int[] numeros, int total, int totalPaginas)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        var bruno = await GravarBrunoAsync(api);
        var diego = await GravarDiegoAsync(api);
        await AbrirOsMesmosChamadosParaAsync(api, cliente, bruno, diego);
        api.Entrar(cliente, diego);

        var lista = await ListarAsync(cliente, parametros);

        Assert.Equal(numeros, LerNumeros(lista));
        Assert.Equal(total, lista.GetProperty("total").GetInt32());
        Assert.Equal(totalPaginas, lista.GetProperty("totalPaginas").GetInt32());
    }

    // No fim, 1 e 2 são do Bruno, e 3 e 4, do Diego. O 3 é igual ao 1, e o 4, ao 2: só a visibilidade os separa, e sem ela
    // qualquer filtro traria o par inteiro.
    private static async Task AbrirOsMesmosChamadosParaAsync(
        ApiDeTeste api, HttpClient cliente, Usuario bruno, Usuario diego)
    {
        foreach (var pessoa in new[] { bruno, diego })
        {
            api.Entrar(cliente, pessoa);
            await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
            await ChamadoDeTeste.AbrirAsync(cliente, new
            {
                titulo = "Saldo errado",
                descricao = "A entrada contou duas vezes.",
                prioridade = "Baixa",
                modulo = "Estoque",
            });
        }

        api.Entrar(cliente, api.Ana);

        foreach (var numero in new[] { 1, 3 })
        {
            var assumir = await cliente.PostAsync($"/api/tickets/{numero}/assumir", content: null);

            Assert.Equal(HttpStatusCode.NoContent, assumir.StatusCode);
        }

        // Passa do prazo da prioridade Alta, de 8 horas, mas não do da Baixa: 1 e 3 ficam atrasados.
        api.Relogio.Avancar(TimeSpan.FromHours(8) + TimeSpan.FromSeconds(1));
    }

    private static Task<Usuario> GravarBrunoAsync(ApiDeTeste api) =>
        api.GravarUsuarioAsync("Bruno Lima", "bruno@empresa.com", Perfil.Cliente);

    private static Task<Usuario> GravarDiegoAsync(ApiDeTeste api) =>
        api.GravarUsuarioAsync("Diego Rocha", "diego@empresa.com", Perfil.Cliente);

    private static async Task<int> AbrirAsync(HttpClient cliente)
    {
        var chamado = await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        return chamado.GetProperty("id").GetInt32();
    }

    private static Task<HttpResponseMessage> DetalharAsync(HttpClient cliente, int id) =>
        cliente.GetAsync($"/api/tickets/{id}");

    private static Task<HttpResponseMessage> ComentarAsync(HttpClient cliente, int id) =>
        cliente.PostAsJsonAsync($"/api/tickets/{id}/comentarios", new { texto = "Qual é o número da nota?" });

    private static async Task<JsonElement> ListarAsync(HttpClient cliente, string parametros = "")
    {
        var resposta = await cliente.GetAsync($"/api/tickets{parametros}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static IEnumerable<int> LerNumeros(JsonElement lista) =>
        lista.GetProperty("itens").EnumerateArray().Select(item => item.GetProperty("id").GetInt32());

    private static async Task AssertNaoEncontradoAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(404, problema?.Status);
        Assert.Equal("Chamado não encontrado.", problema?.Detail);
    }

    private static async Task AssertQuantidadeDeComentariosAsync(HttpClient cliente, int id, int quantidade)
    {
        var chamado = await cliente.GetFromJsonAsync<JsonElement>($"/api/tickets/{id}");

        Assert.Equal(quantidade, chamado.GetProperty("comentarios").GetArrayLength());
    }
}
