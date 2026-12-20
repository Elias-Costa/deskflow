using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Infrastructure.Persistence;

// Deixa o banco pronto para quem acabou de clonar o projeto (RNF-12).
public static class CargaDeDesenvolvimento
{
    // Não é hash de senha nenhuma: ocupa o campo obrigatório enquanto não há login, e ninguém entra com ele.
    private const string MarcadorSemHash = "sem-hash";

    // O Id vem de fora porque o usuário fixo é da Api, que este projeto não pode conhecer (RNF-01).
    public static async Task PrepararAsync(
        AppDbContext contexto, Guid idDaAgente, CancellationToken cancellationToken = default)
    {
        await contexto.Database.MigrateAsync(cancellationToken);

        if (await contexto.Usuarios.AnyAsync(cancellationToken))
        {
            return;
        }

        var cliente = Usuario.Criar("Bruno Lima", "bruno@empresa.com", MarcadorSemHash, Perfil.Cliente);
        var agente = Usuario.Criar("Ana Souza", "ana@empresa.com", MarcadorSemHash, Perfil.Agente);
        var admin = Usuario.Criar("Carla Mendes", "carla@empresa.com", MarcadorSemHash, Perfil.Admin);

        // Provisório, enquanto não há login: os chamados apontam para o usuário fixo, e o Criar sempre sorteia um Id. A
        // troca é feita pelo EF Core para que o domínio não ganhe um jeito de escolher o Id.
        contexto.Entry(agente).Property(usuario => usuario.Id).CurrentValue = idDaAgente;

        contexto.Usuarios.AddRange(cliente, agente, admin);
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
