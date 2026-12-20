using DeskFlow.Application.Common;
using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    // O comentário não tem DbSet de propósito: por ele, daria para comentar sem passar pelas regras do chamado (RN-06).
    public DbSet<Ticket> Tickets => Set<Ticket>();

    // Procura no projeto inteiro para que a configuração de uma tabela nova não dependa de alguém registrá-la aqui.
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
