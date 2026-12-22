using DeskFlow.Domain.Usuarios;

namespace DeskFlow.UnitTests.Usuarios;

public class PerfilTests
{
    [Theory]
    [InlineData(Perfil.Agente)]
    [InlineData(Perfil.Admin)]
    public void Agente_e_admin_sao_atendentes(Perfil perfil)
    {
        Assert.True(perfil.EhAtendente());
    }

    // Zero é o valor de um enum que ninguém preencheu, e 99 é um número que chegou de fora sem conferência: na dúvida, a
    // permissão é negada.
    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData((Perfil)0)]
    [InlineData((Perfil)99)]
    public void Cliente_e_perfil_inexistente_nao_sao_atendentes(Perfil perfil)
    {
        Assert.False(perfil.EhAtendente());
    }

    [Fact]
    public void Admin_e_admin()
    {
        Assert.True(Perfil.Admin.EhAdmin());
    }

    [Theory]
    [InlineData(Perfil.Cliente)]
    [InlineData(Perfil.Agente)]
    [InlineData((Perfil)0)]
    [InlineData((Perfil)99)]
    public void Outro_perfil_e_perfil_inexistente_nao_sao_admin(Perfil perfil)
    {
        Assert.False(perfil.EhAdmin());
    }
}
