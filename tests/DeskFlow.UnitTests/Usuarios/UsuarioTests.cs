using System.Globalization;
using DeskFlow.Domain.Common;
using DeskFlow.Domain.Usuarios;

namespace DeskFlow.UnitTests.Usuarios;

public class UsuarioTests
{
    private const string SenhaHash = "hash-de-exemplo";

    [Fact]
    public void Usuario_guarda_o_nome_o_email_e_o_hash_da_senha()
    {
        var usuario = Usuario.Criar("Ana Souza", "ana@empresa.com", SenhaHash, Perfil.Cliente);

        Assert.Equal("Ana Souza", usuario.Nome);
        Assert.Equal("ana@empresa.com", usuario.Email);
        Assert.Equal(SenhaHash, usuario.SenhaHash);
    }

    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    [InlineData(Perfil.Admin)]
    public void Usuario_guarda_o_perfil(Perfil perfil)
    {
        var usuario = Usuario.Criar("Ana Souza", "ana@empresa.com", SenhaHash, perfil);

        Assert.Equal(perfil, usuario.Perfil);
    }

    [Fact]
    public void Cada_usuario_nasce_com_um_id_proprio()
    {
        var primeiro = Usuario.Criar("Ana Souza", "ana@empresa.com", SenhaHash, Perfil.Cliente);
        var segundo = Usuario.Criar("Bruno Lima", "bruno@empresa.com", SenhaHash, Perfil.Cliente);

        Assert.NotEqual(Guid.Empty, primeiro.Id);
        Assert.NotEqual(primeiro.Id, segundo.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_cria_usuario_sem_nome(string nome)
    {
        Assert.Throws<DomainException>(
            () => Usuario.Criar(nome, "ana@empresa.com", SenhaHash, Perfil.Cliente));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_cria_usuario_sem_email(string email)
    {
        Assert.Throws<DomainException>(
            () => Usuario.Criar("Ana Souza", email, SenhaHash, Perfil.Cliente));
    }

    [Fact]
    public void Remove_os_espacos_das_pontas_do_nome()
    {
        var usuario = Usuario.Criar("  Ana Souza  ", "ana@empresa.com", SenhaHash, Perfil.Cliente);

        Assert.Equal("Ana Souza", usuario.Nome);
    }

    [Theory]
    [InlineData("  ana@empresa.com  ")]
    [InlineData("Ana@Empresa.COM")]
    [InlineData("  ANA@EMPRESA.COM  ")]
    public void Email_e_guardado_sem_espacos_nas_pontas_e_em_minusculas(string email)
    {
        var usuario = Usuario.Criar("Ana Souza", email, SenhaHash, Perfil.Cliente);

        Assert.Equal("ana@empresa.com", usuario.Email);
    }

    // Em turco, a minúscula de "I" é "ı", sem pingo: é um idioma em que seguir a máquina mudaria o e-mail.
    [Fact]
    public void Email_em_minusculas_nao_depende_do_idioma_da_maquina()
    {
        var culturaOriginal = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            var usuario = Usuario.Criar("Iris Souza", "IRIS@EMPRESA.COM", SenhaHash, Perfil.Cliente);

            Assert.Equal("iris@empresa.com", usuario.Email);
        }
        finally
        {
            // Sem restaurar, os testes seguintes rodariam em turco e dependeriam da ordem de execução.
            CultureInfo.CurrentCulture = culturaOriginal;
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_cria_usuario_sem_hash_da_senha(string senhaHash)
    {
        Assert.Throws<ArgumentException>(
            () => Usuario.Criar("Ana Souza", "ana@empresa.com", senhaHash, Perfil.Cliente));
    }

    // Zero é o valor de um enum que ninguém preencheu, e 99 é um número que chegou de fora sem conferência.
    [Theory]
    [InlineData((Perfil)0)]
    [InlineData((Perfil)99)]
    public void Nao_cria_usuario_com_perfil_inexistente(Perfil inexistente)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Usuario.Criar("Ana Souza", "ana@empresa.com", SenhaHash, inexistente));
    }
}
