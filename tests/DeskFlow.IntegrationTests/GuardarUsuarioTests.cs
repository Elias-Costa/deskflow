using DeskFlow.Domain.Common;
using DeskFlow.Domain.Usuarios;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.IntegrationTests;

public class GuardarUsuarioTests
{
    private const string SenhaHash = "hash-de-exemplo";

    // Os números do SQL Server para cada recusa. Sem conferi-los, o teste passaria com qualquer erro ao salvar.
    private const int ValorRepetidoEmIndiceUnico = 2601;
    private const int TextoMaiorQueAColuna = 2628;

    private static readonly Email EmailDaAna = Email.Criar("ana@empresa.com");

    [Fact]
    public async Task Usuario_gravado_volta_igual_em_outro_contexto()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var gravado = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, Perfil.Agente);

        await GravarAsync(conexao, gravado);

        // O contexto que gravou devolveria o objeto que já tem na memória, sem ler as colunas.
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);
        var lido = await contexto.Usuarios.SingleAsync();

        Assert.Equal(gravado.Id, lido.Id);
        Assert.Equal("Ana Souza", lido.Nome);
        Assert.Equal("ana@empresa.com", lido.Email.Valor);
        Assert.Equal(SenhaHash, lido.SenhaHash);
        Assert.Equal(Perfil.Agente, lido.Perfil);
    }

    [Fact]
    public async Task O_banco_recusa_dois_usuarios_com_o_mesmo_email()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        await GravarAsync(conexao, Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, Perfil.Cliente));

        var erro = await Assert.ThrowsAsync<DbUpdateException>(
            () => GravarAsync(conexao, Usuario.Criar("Ana Lima", EmailDaAna, SenhaHash, Perfil.Cliente)));

        Assert.Equal(ValorRepetidoEmIndiceUnico, NumeroDoErro(erro));
    }

    [Fact]
    public async Task O_banco_recusa_nome_com_mais_de_100_caracteres()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var nome = new string('a', 101);

        var erro = await Assert.ThrowsAsync<DbUpdateException>(
            () => GravarAsync(conexao, Usuario.Criar(nome, EmailDaAna, SenhaHash, Perfil.Cliente)));

        Assert.Equal(TextoMaiorQueAColuna, NumeroDoErro(erro));
    }

    // Por SQL, porque o Email recusa esse tamanho antes, e não há como criar um Usuario com ele. Sem o SaveChanges, o erro
    // chega sem a DbUpdateException em volta.
    [Fact]
    public async Task O_banco_recusa_email_com_mais_de_200_caracteres()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var email = "@empresa.com".PadLeft(201, 'a');

        var erro = await Assert.ThrowsAsync<SqlException>(() => InserirPorSqlAsync(conexao, email));

        Assert.Equal(TextoMaiorQueAColuna, erro.Number);
    }

    // O valor foi gravado por fora da aplicação, e mesmo assim não vira um Email que a regra recusa (RN-08).
    [Fact]
    public async Task Email_invalido_gravado_por_sql_lanca_excecao_ao_ser_lido()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        await InserirPorSqlAsync(conexao, "Ana <ana@empresa.com>");

        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        await Assert.ThrowsAsync<DomainException>(() => contexto.Usuarios.SingleAsync());
    }

    private static async Task GravarAsync(string conexao, Usuario usuario)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
    }

    private static async Task InserirPorSqlAsync(string conexao, string email)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        await contexto.Database.ExecuteSqlRawAsync(
            "INSERT INTO Usuarios (Id, Nome, Email, SenhaHash, Perfil) " +
            "VALUES (NEWID(), 'Ana Souza', @email, 'hash-de-exemplo', 'Cliente')",
            new SqlParameter("@email", email));
    }

    private static int NumeroDoErro(DbUpdateException erro) =>
        Assert.IsType<SqlException>(erro.InnerException).Number;
}
