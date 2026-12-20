using DeskFlow.Domain.Tickets;
using Microsoft.Extensions.Logging;

namespace DeskFlow.Application.Tickets;

// O convite só vai para o log: não há envio de e-mail (RF-10).
public sealed class ConviteParaPesquisaNoLog(ILogger<ConviteParaPesquisaNoLog> logger) : ITratadorDeTicketResolvido
{
    public void Tratar(TicketResolvido evento)
    {
        // A data tem formato próprio porque o log usa o padrão americano: 5 de janeiro sairia como 01/05/2026, que aqui se lê
        // como 1º de maio.
        logger.LogInformation(
            "Convite para a pesquisa de satisfação do chamado {TicketId}, resolvido em {ResolvidoEm:yyyy-MM-dd HH:mm:ss zzz}.",
            evento.TicketId,
            evento.ResolvidoEm);
    }
}
