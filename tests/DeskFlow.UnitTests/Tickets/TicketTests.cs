using DeskFlow.Domain.Common;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.UnitTests.Tickets;

public class TicketTests
{
    private static readonly DateTimeOffset Agora = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid SolicitanteId = Guid.NewGuid();

    [Fact]
    public void Chamado_nasce_aberto_e_sem_responsavel()
    {
        var ticket = Ticket.Abrir("Impressora parada", "Não liga desde ontem.", Prioridade.Media, SolicitanteId, Agora);

        Assert.Equal(StatusTicket.Aberto, ticket.Status);
        Assert.Null(ticket.ResponsavelId);
    }

    [Fact]
    public void Chamado_guarda_a_prioridade_e_o_solicitante()
    {
        var ticket = Ticket.Abrir("Impressora parada", "Não liga desde ontem.", Prioridade.Media, SolicitanteId, Agora);

        Assert.Equal(Prioridade.Media, ticket.Prioridade);
        Assert.Equal(SolicitanteId, ticket.SolicitanteId);
    }

    [Fact]
    public void Chamado_guarda_a_data_de_abertura()
    {
        var ticket = Ticket.Abrir("Impressora parada", "Não liga desde ontem.", Prioridade.Media, SolicitanteId, Agora);

        Assert.Equal(Agora, ticket.AbertoEm);
    }

    [Fact]
    public void Prazo_conta_a_partir_da_abertura()
    {
        var ticket = Ticket.Abrir("Sistema fora do ar", "Ninguém consegue entrar.", Prioridade.Critica, SolicitanteId, Agora);

        Assert.Equal(Agora.AddHours(4), ticket.Prazo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_abre_chamado_sem_titulo(string titulo)
    {
        Assert.Throws<DomainException>(
            () => Ticket.Abrir(titulo, "Não liga desde ontem.", Prioridade.Media, SolicitanteId, Agora));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_abre_chamado_sem_descricao(string descricao)
    {
        Assert.Throws<DomainException>(
            () => Ticket.Abrir("Impressora parada", descricao, Prioridade.Media, SolicitanteId, Agora));
    }

    [Fact]
    public void Nao_abre_chamado_com_prioridade_inexistente()
    {
        // Sem prioridade válida não há prazo, e um chamado sem prazo não pode existir.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Ticket.Abrir("Impressora parada", "Não liga desde ontem.", (Prioridade)0, SolicitanteId, Agora));
    }

    [Fact]
    public void Remove_os_espacos_das_pontas_do_titulo_e_da_descricao()
    {
        var ticket = Ticket.Abrir("  Impressora parada  ", "  Não liga desde ontem.  ", Prioridade.Media, SolicitanteId, Agora);

        Assert.Equal("Impressora parada", ticket.Titulo);
        Assert.Equal("Não liga desde ontem.", ticket.Descricao);
    }
}
