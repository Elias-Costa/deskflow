using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeskFlow.Infrastructure.Persistence;

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    // A busca não diferencia maiúsculas (RF-04), mas diferencia acento. Declarada aqui para que o resultado não dependa de como
    // cada servidor foi configurado.
    private const string CollationDaBusca = "Latin1_General_100_CI_AS";

    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.Property(ticket => ticket.Titulo).HasMaxLength(120).UseCollation(CollationDaBusca);
        builder.Property(ticket => ticket.Descricao).HasMaxLength(4000).UseCollation(CollationDaBusca);

        // Como texto, quem consulta o banco lê "Aberto", e reordenar o enum não muda chamado nenhum. A prioridade continua
        // como número, que é o padrão, porque a lista ordena por ela (RF-04).
        builder.Property(ticket => ticket.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(ticket => ticket.Modulo).HasConversion<string>().HasMaxLength(30);

        // O SQL Server troca este valor a cada mudança na linha. O EF Core só grava se ele ainda for o que foi lido, e por isso
        // quem chega depois de outra pessoa é recusado (RNF-10). Só existe aqui porque nenhuma regra do chamado o usa.
        builder.Property<byte[]>("Versao").IsRowVersion();

        // Um por filtro da lista (RNF-11). O da prioridade inclui o prazo, na ordem da lista: quem filtra por prioridade já
        // recebe os chamados ordenados, e o banco não precisa ordená-los de novo (RF-04). Ele não serve ao filtro de atrasados,
        // que procura pelo prazo em qualquer prioridade: por isso o prazo tem também o seu.
        builder.HasIndex(ticket => ticket.Status);
        builder.HasIndex(ticket => ticket.Modulo);
        builder.HasIndex(ticket => new { ticket.Prioridade, ticket.Prazo }).IsDescending(true, false);
        builder.HasIndex(ticket => ticket.Prazo);

        // O padrão das chaves obrigatórias é a exclusão em cascata. Ela abriria dois caminhos do usuário até o comentário,
        // direto e pelo chamado, e o SQL Server recusa criar tabelas assim. Como nada é excluído, Restrict não atrapalha.
        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(ticket => ticket.SolicitanteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(ticket => ticket.ResponsavelId)
            .OnDelete(DeleteBehavior.Restrict);

        // A coluna TicketId só existe aqui, porque o comentário não conhece o seu chamado. Sem o IsRequired, ela aceitaria
        // nulo, e o banco guardaria comentário sem chamado.
        builder.HasMany(ticket => ticket.Comentarios)
            .WithOne()
            .HasForeignKey("TicketId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Os eventos só existem na memória, até alguém reagir a eles depois de salvar. Sem isto, o EF Core veria na lista uma
        // tabela, e o evento não tem chave.
        builder.Ignore(ticket => ticket.Eventos);
    }
}
