using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DeskFlow.IntegrationTests;

public class ListarTicketsTests
{
    private const string PaginaInvalida = "A página deve ser maior que zero.";
    private const string TamanhoInvalido = "O tamanho da página deve ser de 1 a 100.";
    private const string ValorInvalido = "O valor informado não é válido.";

    [Fact]
    public async Task Cada_item_traz_so_os_dados_da_linha()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        var lista = await ListarAsync(cliente);

        var item = Assert.Single(lista.GetProperty("itens").EnumerateArray());
        HashSet<string> campos =
            ["id", "titulo", "status", "prioridade", "solicitante", "responsavel", "prazo", "atrasado"];
        Assert.Equal(campos, item.EnumerateObject().Select(campo => campo.Name).ToHashSet());

        Assert.Equal(1, item.GetProperty("id").GetInt32());
        Assert.Equal("Nota fiscal rejeitada", item.GetProperty("titulo").GetString());
        Assert.Equal("Aberto", item.GetProperty("status").GetString());
        Assert.Equal("Alta", item.GetProperty("prioridade").GetString());
        Assert.Equal(api.Ana.Id, item.GetProperty("solicitante").GetProperty("id").GetGuid());
        Assert.Equal(api.Ana.Nome, item.GetProperty("solicitante").GetProperty("nome").GetString());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("responsavel").ValueKind);
        Assert.Equal(ApiDeTeste.Agora.AddHours(8), item.GetProperty("prazo").GetDateTimeOffset());
        Assert.False(item.GetProperty("atrasado").GetBoolean());
    }

    [Fact]
    public async Task O_item_fica_atrasado_quando_o_relogio_passa_do_prazo()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);

        api.Relogio.Avancar(TimeSpan.FromHours(8));
        api.Entrar(cliente, api.Ana);
        var noPrazo = await ListarAsync(cliente);

        api.Relogio.Avancar(TimeSpan.FromSeconds(1));
        var depoisDoPrazo = await ListarAsync(cliente);

        Assert.False(noPrazo.GetProperty("itens")[0].GetProperty("atrasado").GetBoolean());
        Assert.True(depoisDoPrazo.GetProperty("itens")[0].GetProperty("atrasado").GetBoolean());
    }

    [Fact]
    public async Task A_maior_prioridade_vem_primeiro_mesmo_com_prazo_mais_distante()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        // Com três dias entre as aberturas, o prazo mais próximo é o da prioridade menor: a ordem por prazo daria o contrário.
        foreach (var prioridade in new[] { "Baixa", "Media", "Alta", "Critica" })
        {
            await AbrirAsync(cliente, prioridade);
            api.Relogio.Avancar(TimeSpan.FromDays(3));
            api.Entrar(cliente, api.Ana);
        }

        var lista = await ListarAsync(cliente);

        var prioridades = lista.GetProperty("itens").EnumerateArray()
            .Select(item => item.GetProperty("prioridade").GetString());
        Assert.Equal(["Critica", "Alta", "Media", "Baixa"], prioridades);
    }

    [Fact]
    public async Task Na_mesma_prioridade_o_prazo_mais_proximo_vem_primeiro()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        // O relógio volta entre as aberturas para que o maior número tenha o menor prazo: a ordem por número daria o contrário.
        for (var i = 0; i < 3; i++)
        {
            await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
            api.Relogio.Avancar(TimeSpan.FromHours(-1));
            api.Entrar(cliente, api.Ana);
        }

        var lista = await ListarAsync(cliente);

        Assert.Equal([3, 2, 1], LerNumeros(lista));
    }

    [Fact]
    public async Task Sem_parametros_devolve_a_primeira_pagina_com_20_itens()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirVariosAsync(cliente, 21);

        var lista = await ListarAsync(cliente);

        Assert.Equal(Enumerable.Range(1, 20), LerNumeros(lista));
        AssertPaginacao(lista, total: 21, pagina: 1, tamanhoPagina: 20, totalPaginas: 2);
    }

    [Fact]
    public async Task Com_prioridade_e_prazo_iguais_nenhum_item_se_repete_nem_some_entre_as_paginas()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirVariosAsync(cliente, 45);

        var primeira = await ListarAsync(cliente, "?pagina=1&tamanhoPagina=20");
        var segunda = await ListarAsync(cliente, "?pagina=2&tamanhoPagina=20");
        var ultima = await ListarAsync(cliente, "?pagina=3&tamanhoPagina=20");

        Assert.Equal(Enumerable.Range(1, 20), LerNumeros(primeira));
        Assert.Equal(Enumerable.Range(21, 20), LerNumeros(segunda));
        Assert.Equal(Enumerable.Range(41, 5), LerNumeros(ultima));
        AssertPaginacao(ultima, total: 45, pagina: 3, tamanhoPagina: 20, totalPaginas: 3);
    }

    [Fact]
    public async Task Ultima_pagina_completa_nao_cria_uma_pagina_a_mais()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirVariosAsync(cliente, 4);

        var lista = await ListarAsync(cliente, "?pagina=2&tamanhoPagina=2");

        Assert.Equal([3, 4], LerNumeros(lista));
        AssertPaginacao(lista, total: 4, pagina: 2, tamanhoPagina: 2, totalPaginas: 2);
    }

    [Fact]
    public async Task Sem_chamados_a_lista_vem_vazia_e_os_totais_em_zero()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        var lista = await ListarAsync(cliente);

        Assert.Empty(LerNumeros(lista));
        AssertPaginacao(lista, total: 0, pagina: 1, tamanhoPagina: 20, totalPaginas: 0);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(int.MaxValue)]
    public async Task Pagina_alem_da_ultima_vem_vazia_com_o_total_correto(int pagina)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirVariosAsync(cliente, 3);

        var lista = await ListarAsync(cliente, $"?pagina={pagina}");

        Assert.Empty(LerNumeros(lista));
        AssertPaginacao(lista, total: 3, pagina, tamanhoPagina: 20, totalPaginas: 1);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(100, 1)]
    public async Task Aceita_tamanho_de_pagina_nos_limites(int tamanhoPagina, int totalPaginas)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirVariosAsync(cliente, 2);

        var lista = await ListarAsync(cliente, $"?tamanhoPagina={tamanhoPagina}");

        AssertPaginacao(lista, total: 2, pagina: 1, tamanhoPagina, totalPaginas);
    }

    [Theory]
    [InlineData("?status=EmAtendimento", new[] { 1, 3, 4 })]
    [InlineData("?prioridade=Alta", new[] { 1, 2, 3 })]
    [InlineData("?modulo=Fiscal", new[] { 1, 2, 4 })]
    [InlineData("?status=EmAtendimento&prioridade=Alta&modulo=Fiscal", new[] { 1 })]
    public async Task Cada_filtro_vale_sozinho_e_junto_com_os_outros(string parametros, int[] numeros)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirChamadosVariadosAsync(cliente);

        var lista = await ListarAsync(cliente, parametros);

        Assert.Equal(numeros, LerNumeros(lista));
    }

    [Fact]
    public async Task Os_totais_contam_so_o_que_passou_pelo_filtro()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirChamadosVariadosAsync(cliente);

        var lista = await ListarAsync(cliente, "?prioridade=Alta&modulo=Fiscal&pagina=2&tamanhoPagina=1");

        Assert.Equal([2], LerNumeros(lista));
        AssertPaginacao(lista, total: 2, pagina: 2, tamanhoPagina: 1, totalPaginas: 2);
    }

    [Theory]
    [InlineData("?status=")]
    [InlineData("?prioridade=")]
    [InlineData("?modulo=")]
    public async Task Filtro_vazio_nao_filtra(string parametros)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirChamadosVariadosAsync(cliente);

        var lista = await ListarAsync(cliente, parametros);

        Assert.Equal([1, 2, 3, 4], LerNumeros(lista));
    }

    [Theory]
    [InlineData("?somenteAtrasados=true", new[] { 1, 2 })]
    [InlineData("?somenteAtrasados=true&modulo=Fiscal", new[] { 1 })]
    [InlineData("?somenteAtrasados=true&status=Resolvido", new int[0])]
    [InlineData("?somenteAtrasados=false", new[] { 5, 1, 2, 3, 4 })]
    [InlineData("?somenteAtrasados=", new[] { 5, 1, 2, 3, 4 })]
    public async Task Somente_atrasados_traz_so_quem_passou_do_prazo_sem_resolucao(string parametros, int[] numeros)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirChamadosComESemAtrasoAsync(api, cliente);

        var lista = await ListarAsync(cliente, parametros);

        Assert.Equal(numeros, LerNumeros(lista));
        Assert.Equal(numeros.Length, lista.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("REJEITADA", new[] { 1 })]
    [InlineData("SEMENTES", new[] { 1 })]
    [InlineData("nota", new[] { 1, 2 })]
    [InlineData("  nota  ", new[] { 1, 2 })]
    [InlineData("não", new[] { 1 })]
    [InlineData("nao", new int[0])]
    [InlineData("%", new[] { 3 })]
    [InlineData("_", new[] { 3 })]
    [InlineData("' OR 1=1 --", new int[0])]
    [InlineData("", new[] { 1, 2, 3 })]
    [InlineData("   ", new[] { 1, 2, 3 })]
    public async Task A_busca_procura_o_texto_no_titulo_e_na_descricao(string busca, int[] numeros)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirChamadosComTextosDiferentesAsync(cliente);

        var lista = await ListarAsync(cliente, $"?busca={Uri.EscapeDataString(busca)}");

        Assert.Equal(numeros, LerNumeros(lista));
        Assert.Equal(numeros.Length, lista.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task A_busca_vale_junto_com_os_filtros()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();
        await AbrirChamadosComTextosDiferentesAsync(cliente);

        var lista = await ListarAsync(cliente, "?busca=nota&modulo=Estoque");

        Assert.Equal([2], LerNumeros(lista));
    }

    [Fact]
    public async Task A_busca_no_limite_de_120_caracteres_nao_e_cortada()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        // O % é o pior caso: cada um vira dois caracteres no SQL, para valer como texto. O chamado 2 tem um a menos, e só uma
        // busca cortada o acharia.
        await AbrirAsync(cliente, "Nota fiscal rejeitada", new string('%', 120), "Fiscal");
        await AbrirAsync(cliente, "Nota fiscal rejeitada", new string('%', 119), "Fiscal");

        var lista = await ListarAsync(cliente, $"?busca={Uri.EscapeDataString(new string('%', 120))}");

        Assert.Equal([1], LerNumeros(lista));
    }

    [Fact]
    public async Task Busca_com_mais_de_120_caracteres_devolve_400()
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        await AssertParametroInvalidoAsync(
            cliente, $"?busca={new string('a', 121)}", "busca", "A busca deve ter até 120 caracteres.");
    }

    [Theory]
    [InlineData("?pagina=0", "pagina", PaginaInvalida)]
    [InlineData("?tamanhoPagina=0", "tamanhoPagina", TamanhoInvalido)]
    [InlineData("?tamanhoPagina=101", "tamanhoPagina", TamanhoInvalido)]
    [InlineData("?pagina=abc", "pagina", ValorInvalido)]
    [InlineData("?pagina=", "pagina", ValorInvalido)]
    [InlineData("?prioridade=alta", "prioridade", ValorInvalido)]
    [InlineData("?prioridade=2", "prioridade", ValorInvalido)]
    [InlineData("?prioridade=99", "prioridade", ValorInvalido)]
    [InlineData("?prioridade=Baixa,Media", "prioridade", ValorInvalido)]
    [InlineData("?prioridade=Alta&prioridade=Baixa", "prioridade", ValorInvalido)]
    [InlineData("?status=Aberto,EmAtendimento", "status", ValorInvalido)]
    [InlineData("?modulo=Compras", "modulo", ValorInvalido)]
    [InlineData("?somenteAtrasados=abc", "somenteAtrasados", ValorInvalido)]
    public async Task Parametro_invalido_devolve_400_com_o_nome_do_campo(string parametros, string campo, string mensagem)
    {
        await using var api = await ApiDeTeste.CriarAsync();
        using var cliente = api.CreateClient();

        await AssertParametroInvalidoAsync(cliente, parametros, campo, mensagem);
    }

    // O chamado 1 passa pelos três filtros, e cada um dos outros falha em um só: ignorar qualquer filtro mudaria a resposta.
    private static async Task AbrirChamadosVariadosAsync(HttpClient cliente)
    {
        await AbrirAsync(cliente, "Alta", "Fiscal");
        await AbrirAsync(cliente, "Alta", "Fiscal");
        await AbrirAsync(cliente, "Alta", "Estoque");
        await AbrirAsync(cliente, "Baixa", "Fiscal");

        foreach (var numero in new[] { 1, 3, 4 })
        {
            var resposta = await cliente.PostAsync($"/api/tickets/{numero}/assumir", content: null);

            Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        }
    }

    // No fim, 1 e 2 estão atrasados. Os outros escapam cada um por um motivo: 3 foi resolvido, 4 ainda tem prazo e 5 está no
    // instante exato do prazo.
    private static async Task AbrirChamadosComESemAtrasoAsync(ApiDeTeste api, HttpClient cliente)
    {
        await AbrirAsync(cliente, "Alta", "Fiscal");
        await AbrirAsync(cliente, "Alta", "Estoque");
        await AbrirAsync(cliente, "Alta", "Fiscal");
        await AbrirAsync(cliente, "Baixa", "Fiscal");

        var assumir = await cliente.PostAsync("/api/tickets/3/assumir", content: null);
        var resolver = await cliente.PatchAsJsonAsync("/api/tickets/3/status", new { status = "Resolvido" });

        Assert.Equal(HttpStatusCode.NoContent, assumir.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, resolver.StatusCode);

        // A prioridade Alta vence em 8 horas, e a Crítica, em 4: aberto 4 horas antes do fim, o chamado 5 vence justo nele.
        api.Relogio.Avancar(TimeSpan.FromHours(4) + TimeSpan.FromSeconds(1));
        api.Entrar(cliente, api.Ana);
        await AbrirAsync(cliente, "Critica", "Fiscal");
        api.Relogio.Avancar(TimeSpan.FromHours(4));
        api.Entrar(cliente, api.Ana);
    }

    // "Nota" está no título do 1 e só na descrição do 2. O % e o _ estão só no 3: se valessem como curinga, trariam todos.
    // O módulo do 3 é o do 2 para que nem a busca nem o filtro, sozinhos, cheguem só ao 2.
    private static async Task AbrirChamadosComTextosDiferentesAsync(HttpClient cliente)
    {
        await AbrirAsync(cliente, "Nota fiscal rejeitada", "A venda de sementes não passa.", "Fiscal");
        await AbrirAsync(cliente, "Saldo errado", "A nota de entrada contou duas vezes.", "Estoque");
        await AbrirAsync(cliente, "Desconto de 10% recusado", "O campo valor_final fica vazio.", "Estoque");
    }

    private static Task AbrirAsync(HttpClient cliente, string prioridade, string modulo = "Fiscal") =>
        ChamadoDeTeste.AbrirAsync(cliente, new
        {
            titulo = "Nota fiscal rejeitada",
            descricao = "A venda de sementes não gera a nota.",
            prioridade,
            modulo,
        });

    private static Task AbrirAsync(HttpClient cliente, string titulo, string descricao, string modulo) =>
        ChamadoDeTeste.AbrirAsync(cliente, new { titulo, descricao, prioridade = "Alta", modulo });

    private static async Task AbrirVariosAsync(HttpClient cliente, int quantidade)
    {
        for (var i = 0; i < quantidade; i++)
        {
            await ChamadoDeTeste.AbrirAsync(cliente, ChamadoDeTeste.Pedido);
        }
    }

    private static async Task<JsonElement> ListarAsync(HttpClient cliente, string parametros = "")
    {
        var resposta = await cliente.GetAsync($"/api/tickets{parametros}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static IEnumerable<int> LerNumeros(JsonElement lista) =>
        lista.GetProperty("itens").EnumerateArray().Select(item => item.GetProperty("id").GetInt32());

    private static async Task AssertParametroInvalidoAsync(
        HttpClient cliente, string parametros, string campo, string mensagem)
    {
        var resposta = await cliente.GetAsync($"/api/tickets{parametros}");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        var erro = Assert.Single(problema.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!);
        Assert.Equal(campo, erro.Key);
        Assert.Equal([mensagem], erro.Value);
    }

    private static void AssertPaginacao(JsonElement lista, int total, int pagina, int tamanhoPagina, int totalPaginas)
    {
        Assert.Equal(total, lista.GetProperty("total").GetInt32());
        Assert.Equal(pagina, lista.GetProperty("pagina").GetInt32());
        Assert.Equal(tamanhoPagina, lista.GetProperty("tamanhoPagina").GetInt32());
        Assert.Equal(totalPaginas, lista.GetProperty("totalPaginas").GetInt32());
    }
}
