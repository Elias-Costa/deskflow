using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.IntegrationTests;

public class GuardarTicketTests
{
    // Os números do SQL Server para cada recusa. Sem conferi-los, o teste passaria com qualquer erro ao salvar.
    private const int ChaveEstrangeiraInexistente = 547;
    private const int TextoMaiorQueAColuna = 2628;

    private static readonly DateTimeOffset Agora = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Chamado_gravado_volta_igual_em_outro_contexto()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var solicitante = CriarUsuario("bruno@empresa.com", Perfil.Cliente);
        var atendente = CriarUsuario("ana@empresa.com", Perfil.Agente);
        await GravarAsync(conexao, solicitante, atendente);

        var gravado = AbrirTicket(solicitante.Id);
        gravado.Assumir(atendente.Id);
        gravado.Comentar(solicitante.Id, "O erro continua.", Agora.AddHours(1));
        gravado.Comentar(atendente.Id, "Corrigido no cadastro do produto.", Agora.AddHours(2));
        gravado.AlterarStatus(StatusTicket.Resolvido, Agora.AddHours(3));
        await GravarAsync(conexao, gravado);

        // O contexto que gravou devolveria o objeto que já tem na memória, sem ler as colunas.
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);
        var lido = await contexto.Tickets.Include(ticket => ticket.Comentarios).SingleAsync();

        Assert.Equal(gravado.Id, lido.Id);
        Assert.Equal("Nota fiscal rejeitada", lido.Titulo);
        Assert.Equal("A venda de sementes não gera a nota.", lido.Descricao);
        Assert.Equal(Prioridade.Alta, lido.Prioridade);
        Assert.Equal(Modulo.Fiscal, lido.Modulo);
        Assert.Equal(StatusTicket.Resolvido, lido.Status);
        Assert.Equal(solicitante.Id, lido.SolicitanteId);
        Assert.Equal(atendente.Id, lido.ResponsavelId);
        Assert.Equal(Agora, lido.AbertoEm);
        Assert.Equal(Agora.AddHours(8), lido.Prazo);
        Assert.Equal(Agora.AddHours(3), lido.ResolvidoEm);

        // Ordenado aqui porque o banco não promete devolver os comentários na ordem em que foram gravados.
        Assert.Collection(
            lido.Comentarios.OrderBy(comentario => comentario.ComentadoEm),
            primeiro =>
            {
                Assert.Equal(solicitante.Id, primeiro.AutorId);
                Assert.Equal("O erro continua.", primeiro.Texto);
                Assert.Equal(Agora.AddHours(1), primeiro.ComentadoEm);
            },
            segundo =>
            {
                Assert.Equal(atendente.Id, segundo.AutorId);
                Assert.Equal("Corrigido no cadastro do produto.", segundo.Texto);
                Assert.Equal(Agora.AddHours(2), segundo.ComentadoEm);
            });
    }

    [Fact]
    public async Task O_numero_do_chamado_so_existe_depois_de_salvar()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var solicitante = CriarUsuario("bruno@empresa.com", Perfil.Cliente);
        await GravarAsync(conexao, solicitante);
        var ticket = AbrirTicket(solicitante.Id);

        Assert.Equal(0, ticket.Id);

        await GravarAsync(conexao, ticket);

        Assert.True(ticket.Id > 0);
    }

    [Fact]
    public async Task O_banco_recusa_solicitante_que_nao_existe()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();

        var erro = await Assert.ThrowsAsync<DbUpdateException>(
            () => GravarAsync(conexao, AbrirTicket(solicitanteId: Guid.NewGuid())));

        Assert.Equal(ChaveEstrangeiraInexistente, NumeroDoErro(erro));
    }

    [Fact]
    public async Task O_banco_recusa_titulo_com_mais_de_120_caracteres()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var solicitante = CriarUsuario("bruno@empresa.com", Perfil.Cliente);
        await GravarAsync(conexao, solicitante);
        var titulo = new string('a', 121);

        var erro = await Assert.ThrowsAsync<DbUpdateException>(
            () => GravarAsync(conexao, AbrirTicket(solicitante.Id, titulo)));

        Assert.Equal(TextoMaiorQueAColuna, NumeroDoErro(erro));
    }

    [Fact]
    public async Task O_banco_recusa_descricao_com_mais_de_4000_caracteres()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var solicitante = CriarUsuario("bruno@empresa.com", Perfil.Cliente);
        await GravarAsync(conexao, solicitante);
        var descricao = new string('a', 4001);

        var erro = await Assert.ThrowsAsync<DbUpdateException>(
            () => GravarAsync(conexao, AbrirTicket(solicitante.Id, descricao: descricao)));

        Assert.Equal(TextoMaiorQueAColuna, NumeroDoErro(erro));
    }

    [Fact]
    public async Task O_banco_recusa_responsavel_que_nao_existe()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var solicitante = CriarUsuario("bruno@empresa.com", Perfil.Cliente);
        await GravarAsync(conexao, solicitante);
        var ticket = AbrirTicket(solicitante.Id);
        ticket.Assumir(atendenteId: Guid.NewGuid());

        var erro = await Assert.ThrowsAsync<DbUpdateException>(() => GravarAsync(conexao, ticket));

        Assert.Equal(ChaveEstrangeiraInexistente, NumeroDoErro(erro));
    }

    [Fact]
    public async Task O_banco_recusa_autor_de_comentario_que_nao_existe()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var solicitante = CriarUsuario("bruno@empresa.com", Perfil.Cliente);
        await GravarAsync(conexao, solicitante);
        var ticket = AbrirTicket(solicitante.Id);
        ticket.Comentar(autorId: Guid.NewGuid(), "O erro continua.", Agora);

        var erro = await Assert.ThrowsAsync<DbUpdateException>(() => GravarAsync(conexao, ticket));

        Assert.Equal(ChaveEstrangeiraInexistente, NumeroDoErro(erro));
    }

    [Fact]
    public async Task O_banco_recusa_comentario_com_mais_de_2000_caracteres()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var solicitante = CriarUsuario("bruno@empresa.com", Perfil.Cliente);
        await GravarAsync(conexao, solicitante);
        var ticket = AbrirTicket(solicitante.Id);
        ticket.Comentar(solicitante.Id, new string('a', 2001), Agora);

        var erro = await Assert.ThrowsAsync<DbUpdateException>(() => GravarAsync(conexao, ticket));

        Assert.Equal(TextoMaiorQueAColuna, NumeroDoErro(erro));
    }

    private static Usuario CriarUsuario(string email, Perfil perfil) =>
        Usuario.Criar("Nome de exemplo", Email.Criar(email), "hash-de-exemplo", perfil);

    private static Ticket AbrirTicket(
        Guid solicitanteId,
        string titulo = "Nota fiscal rejeitada",
        string descricao = "A venda de sementes não gera a nota.") =>
        Ticket.Abrir(titulo, descricao, Prioridade.Alta, Modulo.Fiscal, solicitanteId, Agora);

    private static async Task GravarAsync(string conexao, params object[] entidades)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        contexto.AddRange(entidades);
        await contexto.SaveChangesAsync();
    }

    private static int NumeroDoErro(DbUpdateException erro) =>
        Assert.IsType<SqlException>(erro.InnerException).Number;
}
