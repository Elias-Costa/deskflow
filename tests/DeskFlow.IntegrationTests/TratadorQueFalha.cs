using DeskFlow.Application.Tickets;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.IntegrationTests;

// Fica no lugar do tratador de verdade e falha sempre com a mesma exceção, para que o teste a reconheça no log.
public sealed class TratadorQueFalha : ITratadorDeTicketResolvido
{
    public InvalidOperationException Excecao { get; } = new("Falha simulada do tratador.");

    public void Tratar(TicketResolvido evento) => throw Excecao;
}
