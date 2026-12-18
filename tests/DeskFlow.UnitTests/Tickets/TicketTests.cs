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
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal(StatusTicket.Aberto, ticket.Status);
        Assert.Null(ticket.ResponsavelId);
    }

    [Fact]
    public void Chamado_guarda_a_prioridade_e_o_solicitante()
    {
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal(Prioridade.Media, ticket.Prioridade);
        Assert.Equal(SolicitanteId, ticket.SolicitanteId);
    }

    [Fact]
    public void Chamado_guarda_o_modulo()
    {
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal(Modulo.Fiscal, ticket.Modulo);
    }

    [Fact]
    public void Chamado_guarda_a_data_de_abertura()
    {
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal(Agora, ticket.AbertoEm);
    }

    [Fact]
    public void Prazo_conta_a_partir_da_abertura()
    {
        var ticket = Ticket.Abrir(
            "Sistema fora do ar", "Ninguém consegue entrar.", Prioridade.Critica, Modulo.Outro, SolicitanteId, Agora);

        Assert.Equal(Agora.AddHours(4), ticket.Prazo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_abre_chamado_sem_titulo(string titulo)
    {
        Assert.Throws<DomainException>(
            () => Ticket.Abrir(
                titulo, "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_abre_chamado_sem_descricao(string descricao)
    {
        Assert.Throws<DomainException>(
            () => Ticket.Abrir(
                "Nota fiscal rejeitada", descricao, Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora));
    }

    [Fact]
    public void Nao_abre_chamado_com_prioridade_inexistente()
    {
        // Sem prioridade válida não há prazo, e um chamado sem prazo não pode existir.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Ticket.Abrir(
                "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", (Prioridade)0, Modulo.Fiscal, SolicitanteId, Agora));
    }

    // Zero é o valor de um enum que ninguém preencheu, e 99 é um número que chegou de fora sem conferência.
    [Theory]
    [InlineData((Modulo)0)]
    [InlineData((Modulo)99)]
    public void Nao_abre_chamado_com_modulo_inexistente(Modulo inexistente)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Ticket.Abrir(
                "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, inexistente, SolicitanteId, Agora));
    }

    [Fact]
    public void Remove_os_espacos_das_pontas_do_titulo_e_da_descricao()
    {
        var ticket = Ticket.Abrir(
            "  Nota fiscal rejeitada  ", "  A venda de sementes não gera a nota.  ", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal("Nota fiscal rejeitada", ticket.Titulo);
        Assert.Equal("A venda de sementes não gera a nota.", ticket.Descricao);
    }

    [Fact]
    public void Assumir_chamado_aberto_define_o_responsavel_e_inicia_o_atendimento()
    {
        var atendenteId = Guid.NewGuid();
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        ticket.Assumir(atendenteId);

        Assert.Equal(atendenteId, ticket.ResponsavelId);
        Assert.Equal(StatusTicket.EmAtendimento, ticket.Status);
    }

    [Fact]
    public void Assumir_chamado_em_atendimento_troca_so_o_responsavel()
    {
        var primeiroAtendenteId = Guid.NewGuid();
        var segundoAtendenteId = Guid.NewGuid();
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);
        ticket.Assumir(primeiroAtendenteId);

        ticket.Assumir(segundoAtendenteId);

        Assert.Equal(segundoAtendenteId, ticket.ResponsavelId);
        Assert.Equal(StatusTicket.EmAtendimento, ticket.Status);
    }
}
