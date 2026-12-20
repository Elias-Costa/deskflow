using DeskFlow.Application.Tickets;
using DeskFlow.Domain.Tickets;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DeskFlow.Infrastructure.Persistence;

// Entrega os eventos dos chamados só depois que o banco confirmou a gravação: antes disso, um convite poderia anunciar uma
// resolução que o banco recusou (RF-10). Fica no EF Core, e não nos casos de uso, para que nenhum precise se lembrar de publicar.
public sealed class PublicarEventosInterceptor(ITratadorDeTicketResolvido tratador) : SaveChangesInterceptor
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

        foreach (var evento in eventos)
        {
            tratador.Tratar(evento);
        }

        return ValueTask.FromResult(result);
    }
}
