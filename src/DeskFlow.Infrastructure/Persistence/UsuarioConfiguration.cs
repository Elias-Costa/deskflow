using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeskFlow.Infrastructure.Persistence;

public sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.Property(usuario => usuario.Nome).HasMaxLength(100);
        // A leitura passa pelo mesmo Criar do cadastro: um valor que a regra recusa não vira Email nem vindo do banco (RN-08).
        builder.Property(usuario => usuario.Email)
            .HasConversion(email => email.Valor, valor => Email.Criar(valor))
            .HasMaxLength(Email.TamanhoMaximo);

        // Com folga, para que trocar o algoritmo que gera o hash não exija uma migration.
        builder.Property(usuario => usuario.SenhaHash).HasMaxLength(500);

        // Como texto, quem consulta o banco lê "Agente", e reordenar o enum não muda o perfil de ninguém.
        builder.Property(usuario => usuario.Perfil).HasConversion<string>().HasMaxLength(20);

        // Consultar antes de gravar não basta: dois cadastros simultâneos passariam juntos pela consulta (RN-08).
        builder.HasIndex(usuario => usuario.Email).IsUnique();
    }
}
