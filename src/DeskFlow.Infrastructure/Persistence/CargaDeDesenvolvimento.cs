using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Infrastructure.Persistence;

// Deixa o banco pronto para quem acabou de clonar o projeto (RNF-12).
public static class CargaDeDesenvolvimento
{
    // Pública de propósito: com ela, quem clona o projeto entra sem configurar nada. Só existe no banco de desenvolvimento e
    // não protege dado nenhum, então não é um segredo (RNF-15).
    public const string SenhaDeExemplo = "Exemplo@123";

    // Constantes porque é pelo e-mail, que é único, que os chamados acham a pessoa gravada numa subida anterior.
    private const string EmailDoCliente = "bruno@empresa.com";
    private const string EmailDoAdmin = "carla@empresa.com";

    // O Id vem de fora porque o usuário fixo é da Api, que este projeto não pode conhecer (RNF-01).
    public static async Task PrepararAsync(
        AppDbContext contexto,
        Guid idDaAgente,
        IHashDeSenha hashDeSenha,
        TimeProvider relogio,
        CancellationToken cancellationToken = default)
    {
        await contexto.Database.MigrateAsync(cancellationToken);

        // Duas conferências, e não uma, porque um banco pode já ter os usuários e ainda nenhum chamado.
        if (!await contexto.Usuarios.AnyAsync(cancellationToken))
        {
            await CriarUsuariosAsync(contexto, idDaAgente, hashDeSenha, cancellationToken);
        }

        if (!await contexto.Tickets.AnyAsync(cancellationToken))
        {
            await CriarChamadosAsync(contexto, idDaAgente, relogio.GetUtcNow(), cancellationToken);
        }
    }

    private static async Task CriarUsuariosAsync(
        AppDbContext contexto, Guid idDaAgente, IHashDeSenha hashDeSenha, CancellationToken cancellationToken)
    {
        // Um hash por pessoa, e não um só para as três, porque cada senha guardada tem o seu salt (RNF-13).
        var cliente = Usuario.Criar(
            "Bruno Lima", EmailDoCliente, hashDeSenha.Gerar(SenhaDeExemplo), Perfil.Cliente);
        var agente = Usuario.Criar(
            "Ana Souza", "ana@empresa.com", hashDeSenha.Gerar(SenhaDeExemplo), Perfil.Agente);
        var admin = Usuario.Criar(
            "Carla Mendes", EmailDoAdmin, hashDeSenha.Gerar(SenhaDeExemplo), Perfil.Admin);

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
