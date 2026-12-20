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

    // Um campo para cada um porque é pelo e-mail, que é único, que os chamados acham a pessoa gravada numa subida anterior.
    private static readonly Email EmailDoCliente = Email.Criar("bruno@empresa.com");
    private static readonly Email EmailDaAgente = Email.Criar("ana@empresa.com");
    private static readonly Email EmailDoAdmin = Email.Criar("carla@empresa.com");

    public static async Task PrepararAsync(
        AppDbContext contexto,
        IHashDeSenha hashDeSenha,
        TimeProvider relogio,
        CancellationToken cancellationToken = default)
    {
        await contexto.Database.MigrateAsync(cancellationToken);

        // Duas conferências, e não uma, porque um banco pode já ter os usuários e ainda nenhum chamado.
        if (!await contexto.Usuarios.AnyAsync(cancellationToken))
        {
            await CriarUsuariosAsync(contexto, hashDeSenha, cancellationToken);
        }

        if (!await contexto.Tickets.AnyAsync(cancellationToken))
        {
            await CriarChamadosAsync(contexto, relogio.GetUtcNow(), cancellationToken);
        }
    }

    private static async Task CriarUsuariosAsync(
        AppDbContext contexto, IHashDeSenha hashDeSenha, CancellationToken cancellationToken)
    {
        // Um hash por pessoa, e não um só para as três, porque cada senha guardada tem o seu salt (RNF-13).
        var cliente = Usuario.Criar(
            "Bruno Lima", EmailDoCliente, hashDeSenha.Gerar(SenhaDeExemplo), Perfil.Cliente);
        var agente = Usuario.Criar(
            "Ana Souza", EmailDaAgente, hashDeSenha.Gerar(SenhaDeExemplo), Perfil.Agente);
        var admin = Usuario.Criar(
            "Carla Mendes", EmailDoAdmin, hashDeSenha.Gerar(SenhaDeExemplo), Perfil.Admin);

        contexto.Usuarios.AddRange(cliente, agente, admin);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    private static async Task CriarChamadosAsync(
        AppDbContext contexto, DateTimeOffset agora, CancellationToken cancellationToken)
    {
        var idDoCliente = await BuscarIdAsync(contexto, EmailDoCliente, cancellationToken);
        var idDaAgente = await BuscarIdAsync(contexto, EmailDaAgente, cancellationToken);
        var idDoAdmin = await BuscarIdAsync(contexto, EmailDoAdmin, cancellationToken);

        var chamados = ChamadosDeExemplo.Criar(idDoCliente, idDaAgente, idDoAdmin, agora);

        // Alguns exemplos chegam resolvidos, mas ninguém resolveu nada agora. E, como o número só existe depois de salvar, o log
        // mostraria convites para o chamado 0.
        foreach (var chamado in chamados)
        {
            chamado.LimparEventos();
        }

        contexto.Tickets.AddRange(chamados);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    private static Task<Guid> BuscarIdAsync(
        AppDbContext contexto, Email email, CancellationToken cancellationToken) =>
        contexto.Usuarios
            .Where(usuario => usuario.Email == email)
            .Select(usuario => usuario.Id)
            .SingleAsync(cancellationToken);
}
