using DeskFlow.Infrastructure.Seguranca;

namespace DeskFlow.IntegrationTests;

public class HashDeSenhaTests
{
    private const string Senha = "Exemplo@123";

    private readonly HashDeSenha hashDeSenha = new();

    // Com hashes iguais, quem lesse o banco descobriria quais pessoas usam a mesma senha.
    [Fact]
    public void A_mesma_senha_gera_hashes_diferentes_e_os_dois_conferem()
    {
        var primeiro = hashDeSenha.Gerar(Senha);
        var segundo = hashDeSenha.Gerar(Senha);

        Assert.NotEqual(primeiro, segundo);
        Assert.True(hashDeSenha.Conferir(Senha, primeiro));
        Assert.True(hashDeSenha.Conferir(Senha, segundo));
    }

    [Fact]
    public void Senha_errada_nao_confere()
    {
        var hash = hashDeSenha.Gerar(Senha);

        Assert.False(hashDeSenha.Conferir("exemplo@123", hash));
    }
}
