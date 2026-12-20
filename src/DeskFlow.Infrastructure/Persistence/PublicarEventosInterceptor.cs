using DeskFlow.Application.Tickets;
using DeskFlow.Domain.Tickets;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace DeskFlow.Infrastructure.Persistence;

// Entrega os eventos dos chamados só depois que o banco confirmou a gravação: antes disso, um convite poderia anunciar uma
// resolução que o banco recusou (RF-10). Fica no EF Core, e não nos casos de uso, para que nenhum precise se lembrar de publicar.
public sealed class PublicarEventosInterceptor(
    ITratadorDeTicketResolvido tratador,
    ILogger<PublicarEventosInterceptor> logger) : SaveChangesInterceptor
{
    // Só a versão assíncrona, porque todo SaveChanges do projeto é assíncrono.
    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        var chamados = eventData.Context!.ChangeTracker.Entries<Ticket>()
            .Select(entrada => entrada.Entity)
            .ToList();

        // Copiados antes da limpeza porque Eventos mostra a própria lista do chamado. E a limpeza vem antes de tratar para que
        // salvar de novo no mesmo contexto não repita o convite.
        var eventos = chamados.SelectMany(chamado => chamado.Eventos).ToList();

        foreach (var chamado in chamados)
        {
            chamado.LimparEventos();
        }

        // A resolução já foi salva quando o tratador roda: deixar a falha dele subir responderia 500 a uma operação que deu certo
        // (RF-10). O try fica dentro do laço para que a falha de um evento não impeça os seguintes. O evento que falhou se perde,
        // porque guardá-lo para tentar depois exigiria gravá-lo no banco.
        foreach (var evento in eventos)
        {
            try
            {
                tratador.Tratar(evento);
            }
            catch (Exception excecao)
            {
                logger.LogError(
                    excecao,
                    "O tratador da resolução do chamado {TicketId} falhou. O chamado continua resolvido.",
                    evento.TicketId);
            }
        }

        return ValueTask.FromResult(result);
    }
}
