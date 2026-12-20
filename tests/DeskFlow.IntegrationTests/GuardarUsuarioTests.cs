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

    [Fact]
    public async Task Usuario_gravado_volta_igual_em_outro_contexto()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var gravado = Usuario.Criar("Ana Souza", "ana@empresa.com", SenhaHash, Perfil.Agente);

        await GravarAsync(conexao, gravado);

        // O contexto que gravou devolveria o objeto que já tem na memória, sem ler as colunas.
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);
        var lido = await contexto.Usuarios.SingleAsync();

        Assert.Equal(gravado.Id, lido.Id);
        Assert.Equal("Ana Souza", lido.Nome);
        Assert.Equal("ana@empresa.com", lido.Email);
        Assert.Equal(SenhaHash, lido.SenhaHash);
        Assert.Equal(Perfil.Agente, lido.Perfil);
    }

    [Fact]
    public async Task O_banco_recusa_dois_usuarios_com_o_mesmo_email()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        await GravarAsync(conexao, Usuario.Criar("Ana Souza", "ana@empresa.com", SenhaHash, Perfil.Cliente));

        var erro = await Assert.ThrowsAsync<DbUpdateException>(
            () => GravarAsync(conexao, Usuario.Criar("Ana Lima", "ana@empresa.com", SenhaHash, Perfil.Cliente)));

        Assert.Equal(ValorRepetidoEmIndiceUnico, NumeroDoErro(erro));
    }

    [Fact]
    public async Task O_banco_recusa_nome_com_mais_de_100_caracteres()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var nome = new string('a', 101);

        var erro = await Assert.ThrowsAsync<DbUpdateException>(
            () => GravarAsync(conexao, Usuario.Criar(nome, "ana@empresa.com", SenhaHash, Perfil.Cliente)));

        Assert.Equal(TextoMaiorQueAColuna, NumeroDoErro(erro));
    }

    [Fact]
    public async Task O_banco_recusa_email_com_mais_de_200_caracteres()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        var email = "@empresa.com".PadLeft(201, 'a');

        var erro = await Assert.ThrowsAsync<DbUpdateException>(
            () => GravarAsync(conexao, Usuario.Criar("Ana Souza", email, SenhaHash, Perfil.Cliente)));

        Assert.Equal(TextoMaiorQueAColuna, NumeroDoErro(erro));
    }

    private static async Task GravarAsync(string conexao, Usuario usuario)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
    }

    private static int NumeroDoErro(DbUpdateException erro) =>
        Assert.IsType<SqlException>(erro.InnerException).Number;
}
