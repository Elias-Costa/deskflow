using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Infrastructure.Persistence;

// Deixa o banco pronto para quem acabou de clonar o projeto (RNF-12).
public static class CargaDeDesenvolvimento
{
    // Não é hash de senha nenhuma: ocupa o campo obrigatório enquanto não há login, e ninguém entra com ele.
    private const string MarcadorSemHash = "sem-hash";

    // Constantes porque é pelo e-mail, que é único, que os chamados acham a pessoa gravada numa subida anterior.
    private const string EmailDoCliente = "bruno@empresa.com";
    private const string EmailDoAdmin = "carla@empresa.com";

    // O Id vem de fora porque o usuário fixo é da Api, que este projeto não pode conhecer (RNF-01).
    public static async Task PrepararAsync(
        AppDbContext contexto, Guid idDaAgente, TimeProvider relogio, CancellationToken cancellationToken = default)
    {
        await contexto.Database.MigrateAsync(cancellationToken);

        // Duas conferências, e não uma, porque um banco pode já ter os usuários e ainda nenhum chamado.
        if (!await contexto.Usuarios.AnyAsync(cancellationToken))
        {
            await CriarUsuariosAsync(contexto, idDaAgente, cancellationToken);
        }

        if (!await contexto.Tickets.AnyAsync(cancellationToken))
        {
            await CriarChamadosAsync(contexto, idDaAgente, relogio.GetUtcNow(), cancellationToken);
        }
    }

    private static async Task CriarUsuariosAsync(
        AppDbContext contexto, Guid idDaAgente, CancellationToken cancellationToken)
    {
        var cliente = Usuario.Criar("Bruno Lima", EmailDoCliente, MarcadorSemHash, Perfil.Cliente);
        var agente = Usuario.Criar("Ana Souza", "ana@empresa.com", MarcadorSemHash, Perfil.Agente);
        var admin = Usuario.Criar("Carla Mendes", EmailDoAdmin, MarcadorSemHash, Perfil.Admin);

        // Provisório, enquanto não há login: os chamados apontam para o usuário fixo, e o Criar sempre sorteia um Id. A
        // troca é feita pelo EF Core para que o domínio não ganhe um jeito de escolher o Id.
        contexto.Entry(agente).Property(usuario => usuario.Id).CurrentValue = idDaAgente;

        contexto.Usuarios.AddRange(cliente, agente, admin);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    private static async Task CriarChamadosAsync(
        AppDbContext contexto, Guid idDaAgente, DateTimeOffset agora, CancellationToken cancellationToken)
    {
        var idDoCliente = await BuscarIdAsync(contexto, EmailDoCliente, cancellationToken);
        var idDoAdmin = await BuscarIdAsync(contexto, EmailDoAdmin, cancellationToken);

        contexto.Tickets.AddRange(ChamadosDeExemplo.Criar(idDoCliente, idDaAgente, idDoAdmin, agora));
        await contexto.SaveChangesAsync(cancellationToken);
    }

    private static Task<Guid> BuscarIdAsync(
        AppDbContext contexto, string email, CancellationToken cancellationToken) =>
        contexto.Usuarios
            .Where(usuario => usuario.Email == email)
            .Select(usuario => usuario.Id)
            .SingleAsync(cancellationToken);
}
