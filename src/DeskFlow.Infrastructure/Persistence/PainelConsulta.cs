using DeskFlow.Application.Painel;
using DeskFlow.Domain.Tickets;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Infrastructure.Persistence;

public sealed class PainelConsulta(AppDbContext contexto, TimeProvider relogio) : IPainelConsulta
{
    public async Task<PainelResponse> ConsultarAsync(CancellationToken cancellationToken)
    {
        var estaAtrasado = Ticket.AtrasadosEm(relogio.GetUtcNow());

        // Os atrasados são contados dentro de cada grupo para que tudo saia de uma consulta só: com duas, um chamado que
        // mudasse entre elas deixaria o painel com números que não combinam.
        // O AsQueryable está ali porque só o Count dele aceita uma Expression, que é a forma da regra que vira SQL.
        var grupos = await contexto.Tickets.AsNoTracking()
            .GroupBy(ticket => ticket.Status)
            .Select(grupo => new
            {
                Status = grupo.Key,
                Quantidade = grupo.Count(),
                Atrasados = grupo.AsQueryable().Count(estaAtrasado),
            })
            .ToListAsync(cancellationToken);

        // Percorre o enum, e não os grupos, porque o banco não devolve linha para o status sem chamado. O enum está na ordem
        // do fluxo (RN-03).
        var porStatus = Enum.GetValues<StatusTicket>()
            .Select(status => new QuantidadePorStatusResponse(
                status,
                grupos.SingleOrDefault(grupo => grupo.Status == status)?.Quantidade ?? 0))
            .ToList();

        return new PainelResponse(porStatus, grupos.Sum(grupo => grupo.Atrasados));
    }
}
