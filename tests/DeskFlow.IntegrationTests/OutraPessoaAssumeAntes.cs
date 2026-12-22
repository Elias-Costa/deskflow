using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DeskFlow.IntegrationTests;

// Faz outra pessoa assumir o chamado depois que a API o leu e logo antes de ela gravar. Com duas requisições em paralelo, o
// conflito dependeria de sorte. Assim, ele acontece sempre.
public sealed class OutraPessoaAssumeAntes(string conexao, int ticketId, Usuario outraPessoa) : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        // Um contexto próprio, sem este interceptor: pelo da API, a mudança faria parte da mesma gravação, e não de outra.
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        var chamado = await contexto.Tickets.SingleAsync(ticket => ticket.Id == ticketId, cancellationToken);
        chamado.Assumir(outraPessoa.Id);
        await contexto.SaveChangesAsync(cancellationToken);

        return result;
    }
}
