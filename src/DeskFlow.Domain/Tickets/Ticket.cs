using DeskFlow.Domain.Common;

namespace DeskFlow.Domain.Tickets;

public sealed class Ticket
{
    private Ticket(
        string titulo,
        string descricao,
        Prioridade prioridade,
        Guid solicitanteId,
        DateTimeOffset abertoEm,
        DateTimeOffset prazo)
    {
        Titulo = titulo;
        Descricao = descricao;
        Prioridade = prioridade;
        SolicitanteId = solicitanteId;
        AbertoEm = abertoEm;
        Prazo = prazo;
        Status = StatusTicket.Aberto;
    }

    public string Titulo { get; private set; }
    public string Descricao { get; private set; }
    public Prioridade Prioridade { get; private set; }
    public StatusTicket Status { get; private set; }
    public Guid SolicitanteId { get; private set; }
    public Guid? ResponsavelId { get; private set; }
    public DateTimeOffset AbertoEm { get; private set; }
    public DateTimeOffset Prazo { get; private set; }

    public static Ticket Abrir(
        string titulo,
        string descricao,
        Prioridade prioridade,
        Guid solicitanteId,
        DateTimeOffset agora)
    {
        if (string.IsNullOrWhiteSpace(titulo))
        {
            throw new DomainException("O título é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(descricao))
        {
            throw new DomainException("A descrição é obrigatória.");
        }

        var prazo = agora + Sla.Para(prioridade);

        return new Ticket(titulo.Trim(), descricao.Trim(), prioridade, solicitanteId, agora, prazo);
    }
}
