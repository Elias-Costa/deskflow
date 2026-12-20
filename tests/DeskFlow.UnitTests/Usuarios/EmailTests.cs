using System.Globalization;
using DeskFlow.Domain.Common;
using DeskFlow.Domain.Usuarios;

namespace DeskFlow.UnitTests.Usuarios;

public class EmailTests
{
    [Theory]
    [InlineData("ana@empresa.com")]
    [InlineData("ana+suporte@empresa.com")]
    [InlineData("ana@empresa")]
    public void Aceita_um_texto_que_e_so_o_endereco(string texto)
    {
        Assert.True(Email.EhValido(texto));
        Assert.Equal(texto, Email.Criar(texto).Valor);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ana")]
    [InlineData("ana@")]
    [InlineData("@empresa.com")]
    [InlineData("Ana <ana@empresa.com>")]
    [InlineData("<ana@empresa.com>")]
    [InlineData("ana@empresa.com, bruno@empresa.com")]
    [InlineData("ana souza@empresa.com")]
    public void Recusa_um_texto_que_nao_e_so_o_endereco(string texto)
    {
        Assert.False(Email.EhValido(texto));
        Assert.Throws<DomainException>(() => Email.Criar(texto));
    }

    [Fact]
    public void Aceita_200_caracteres_sem_contar_os_espacos_das_pontas()
    {
        var endereco = EnderecoComTamanho(200);

        Assert.Equal(endereco, Email.Criar($"  {endereco}  ").Valor);
    }

    [Fact]
    public void Recusa_201_caracteres()
    {
        var endereco = EnderecoComTamanho(201);

        Assert.False(Email.EhValido(endereco));
        Assert.Throws<DomainException>(() => Email.Criar(endereco));
    }

    [Theory]
    [InlineData("  ana@empresa.com  ")]
    [InlineData("Ana@Empresa.COM")]
    [InlineData("  ANA@EMPRESA.COM  ")]
    public void O_mesmo_endereco_com_maiusculas_e_espacos_diferentes_da_emails_iguais(string texto)
    {
        var email = Email.Criar(texto);

        Assert.Equal("ana@empresa.com", email.Valor);
        Assert.Equal(Email.Criar("ana@empresa.com"), email);
    }

    // Em turco, a minúscula de "I" é "ı", sem pingo: é um idioma em que seguir a máquina mudaria o e-mail.
    [Fact]
    public void As_minusculas_nao_dependem_do_idioma_da_maquina()
    {
        var culturaOriginal = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            Assert.Equal("iris@empresa.com", Email.Criar("IRIS@EMPRESA.COM").Valor);
        }
        finally
        {
            // Sem restaurar, os testes seguintes rodariam em turco e dependeriam da ordem de execução.
            CultureInfo.CurrentCulture = culturaOriginal;
        }
    }

    private static string EnderecoComTamanho(int tamanho)
    {
        const string dominio = "@empresa.com";

        return new string('a', tamanho - dominio.Length) + dominio;
    }
}
