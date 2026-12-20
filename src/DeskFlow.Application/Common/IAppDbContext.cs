using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Application.Common;

// Definida aqui para que os casos de uso gravem sem conhecer o SQL Server, que é assunto da Infrastructure (RNF-01).
public interface IAppDbContext
{
    // O comentário não aparece de propósito: por ele, daria para comentar sem passar pelas regras do chamado (RN-06).
    DbSet<Ticket> Tickets { get; }

    DbSet<Usuario> Usuarios { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
