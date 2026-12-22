using DeskFlow.Domain.Common;
using DeskFlow.Domain.Usuarios;

namespace DeskFlow.UnitTests.Usuarios;

public class UsuarioTests
{
    private const string SenhaHash = "hash-de-exemplo";

    private static readonly Email EmailDaAna = Email.Criar("ana@empresa.com");

    [Fact]
    public void Usuario_guarda_o_nome_o_email_e_o_hash_da_senha()
    {
        var usuario = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, Perfil.Cliente);

        Assert.Equal("Ana Souza", usuario.Nome);
        Assert.Equal("ana@empresa.com", usuario.Email.Valor);
        Assert.Equal(SenhaHash, usuario.SenhaHash);
    }

    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    [InlineData(Perfil.Admin)]
    public void Usuario_guarda_o_perfil(Perfil perfil)
    {
        var usuario = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, perfil);

        Assert.Equal(perfil, usuario.Perfil);
    }

    [Fact]
    public void Cada_usuario_nasce_com_um_id_proprio()
    {
        var primeiro = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, Perfil.Cliente);
        var segundo = Usuario.Criar("Bruno Lima", Email.Criar("bruno@empresa.com"), SenhaHash, Perfil.Cliente);

        Assert.NotEqual(Guid.Empty, primeiro.Id);
        Assert.NotEqual(primeiro.Id, segundo.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_cria_usuario_sem_nome(string nome)
    {
        Assert.Throws<DomainException>(
            () => Usuario.Criar(nome, EmailDaAna, SenhaHash, Perfil.Cliente));
    }

    [Fact]
    public void Remove_os_espacos_das_pontas_do_nome()
    {
        var usuario = Usuario.Criar("  Ana Souza  ", EmailDaAna, SenhaHash, Perfil.Cliente);

        Assert.Equal("Ana Souza", usuario.Nome);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_cria_usuario_sem_hash_da_senha(string senhaHash)
    {
        Assert.Throws<ArgumentException>(
            () => Usuario.Criar("Ana Souza", EmailDaAna, senhaHash, Perfil.Cliente));
    }

    // Zero é o valor de um enum que ninguém preencheu, e 99 é um número que chegou de fora sem conferência.
    [Theory]
    [InlineData((Perfil)0)]
    [InlineData((Perfil)99)]
    public void Nao_cria_usuario_com_perfil_inexistente(Perfil inexistente)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, inexistente));
    }

    [Theory]
    [InlineData(Perfil.Cliente, Perfil.Agente)]
    [InlineData(Perfil.Cliente, Perfil.Admin)]
    [InlineData(Perfil.Agente, Perfil.Cliente)]
    [InlineData(Perfil.Agente, Perfil.Admin)]
    [InlineData(Perfil.Admin, Perfil.Cliente)]
    [InlineData(Perfil.Admin, Perfil.Agente)]
    public void Outra_pessoa_altera_o_perfil(Perfil atual, Perfil novo)
    {
        var usuario = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, atual);

        usuario.AlterarPerfil(novo, Guid.NewGuid());

        Assert.Equal(novo, usuario.Perfil);
    }

    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    [InlineData(Perfil.Admin)]
    public void Alterar_para_o_mesmo_perfil_nao_muda_nada(Perfil perfil)
    {
        var usuario = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, perfil);

        usuario.AlterarPerfil(perfil, Guid.NewGuid());

        Assert.Equal(perfil, usuario.Perfil);
    }

    // O caso do Admin para Admin garante que a recusa vem antes de aceitar o perfil igual.
    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    [InlineData(Perfil.Admin)]
    public void Nao_permite_alterar_o_proprio_perfil(Perfil novo)
    {
        var usuario = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, Perfil.Admin);

        Assert.Throws<DomainException>(() => usuario.AlterarPerfil(novo, usuario.Id));

        Assert.Equal(Perfil.Admin, usuario.Perfil);
    }

    [Theory]
    [InlineData((Perfil)0)]
    [InlineData((Perfil)99)]
    public void Nao_altera_para_perfil_inexistente(Perfil inexistente)
    {
        var usuario = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, Perfil.Cliente);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => usuario.AlterarPerfil(inexistente, Guid.NewGuid()));

        Assert.Equal(Perfil.Cliente, usuario.Perfil);
    }

    [Fact]
    public void Nao_altera_o_perfil_sem_saber_quem_altera()
    {
        var usuario = Usuario.Criar("Ana Souza", EmailDaAna, SenhaHash, Perfil.Cliente);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => usuario.AlterarPerfil(Perfil.Agente, Guid.Empty));

        Assert.Equal(Perfil.Cliente, usuario.Perfil);
    }
}
