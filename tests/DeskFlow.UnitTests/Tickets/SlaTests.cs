using DeskFlow.Domain.Tickets;

namespace DeskFlow.UnitTests.Tickets;

public class SlaTests
{
    [Theory]
    [InlineData(Prioridade.Critica, 4)]
    [InlineData(Prioridade.Alta, 8)]
    [InlineData(Prioridade.Media, 24)]
    [InlineData(Prioridade.Baixa, 72)]
    public void Prazo_depende_da_prioridade(Prioridade prioridade, int horasEsperadas)
    {
        var prazo = Sla.Para(prioridade);

        Assert.Equal(TimeSpan.FromHours(horasEsperadas), prazo);
    }

    [Fact]
    public void Nao_calcula_prazo_para_prioridade_inexistente()
    {
        // Zero é o valor que um enum assume quando ninguém o preenche.
        var inexistente = (Prioridade)0;

        Assert.Throws<ArgumentOutOfRangeException>(() => Sla.Para(inexistente));
    }
}
