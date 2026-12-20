using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeskFlow.Infrastructure.Persistence;

public sealed class ComentarioConfiguration : IEntityTypeConfiguration<Comentario>
{
    public void Configure(EntityTypeBuilder<Comentario> builder)
    {
        // O nome das outras tabelas vem do DbSet, que o comentário não tem. Sem isto, ela se chamaria "Comentario".
        builder.ToTable("Comentarios");

        // A chave só existe aqui porque nenhuma regra usa esse número: ele serve ao banco.
        builder.Property<int>("Id");
        builder.HasKey("Id");

        builder.Property(comentario => comentario.Texto).HasMaxLength(2000);

        // Restrict pelo mesmo motivo das chaves do chamado: o SQL Server recusa dois caminhos de exclusão em cascata.
        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(comentario => comentario.AutorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
