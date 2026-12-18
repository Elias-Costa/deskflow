using DeskFlow.Domain.Common;

namespace DeskFlow.Domain.Tickets;

public sealed class Ticket
{
    private Ticket(
        string titulo,
        string descricao,
        Prioridade prioridade,
        Modulo modulo,
        Guid solicitanteId,
        DateTimeOffset abertoEm,
        DateTimeOffset prazo)
    {
        Titulo = titulo;
        Descricao = descricao;
        Prioridade = prioridade;
        Modulo = modulo;
        SolicitanteId = solicitanteId;
        AbertoEm = abertoEm;
        Prazo = prazo;
        Status = StatusTicket.Aberto;
    }

    public string Titulo { get; private set; }
    public string Descricao { get; private set; }
    public Prioridade Prioridade { get; private set; }
    public Modulo Modulo { get; private set; }
    public StatusTicket Status { get; private set; }
    public Guid SolicitanteId { get; private set; }
    public Guid? ResponsavelId { get; private set; }
    public DateTimeOffset AbertoEm { get; private set; }
    public DateTimeOffset Prazo { get; private set; }

    public static Ticket Abrir(
        string titulo,
        string descricao,
        Prioridade prioridade,
        Modulo modulo,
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

        // O compilador aceita qualquer número convertido para o enum, então a conferência é feita aqui.
        if (!Enum.IsDefined(modulo))
        {
            throw new ArgumentOutOfRangeException(nameof(modulo), modulo, "Módulo inexistente.");
        }

        var prazo = agora + Sla.Para(prioridade);

        return new Ticket(titulo.Trim(), descricao.Trim(), prioridade, modulo, solicitanteId, agora, prazo);
    }

    public void Assumir(Guid atendenteId)
    {
        if (Status is StatusTicket.Resolvido or StatusTicket.Fechado)
        {
            throw new DomainException("Não é possível assumir um chamado resolvido ou fechado.");
        }

        ResponsavelId = atendenteId;

        // Trocar o responsável não responde pelo cliente: o chamado que o aguarda continua aguardando (RN-04).
        if (Status == StatusTicket.Aberto)
        {
            Status = StatusTicket.EmAtendimento;
        }
    }
}
