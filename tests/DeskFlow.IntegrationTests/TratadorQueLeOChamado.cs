using System.Collections.Concurrent;
using DeskFlow.Application.Tickets;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.IntegrationTests;

// Fica no lugar do tratador de verdade e guarda, a cada evento, o status que outra conexão lê no banco naquele momento. Outra
// conexão, e não a da API, porque ela só enxerga o que o banco já confirmou.
public sealed class TratadorQueLeOChamado(string conexao) : ITratadorDeTicketResolvido
{
    public ConcurrentQueue<StatusTicket> StatusLidos { get; } = new();

    public void Tratar(TicketResolvido evento)
    {
        using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        var status = contexto.Tickets
            .Where(ticket => ticket.Id == evento.TicketId)
            .Select(ticket => ticket.Status)
            .Single();

        StatusLidos.Enqueue(status);
    }
}
