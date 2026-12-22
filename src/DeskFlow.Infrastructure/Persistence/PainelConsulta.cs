using Dapper;
using DeskFlow.Application.Painel;
using DeskFlow.Domain.Tickets;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace DeskFlow.Infrastructure.Persistence;

public sealed class PainelConsulta(IConfiguration configuracao, TimeProvider relogio) : IPainelConsulta
{
    // Os atrasados são contados dentro de cada grupo para que tudo saia de uma consulta só: com duas, um chamado que mudasse
    // entre elas deixaria o painel com números que não combinam.
    // A condição do atraso repete a de Ticket.AtrasadosEm, e as duas precisam mudar juntas (RN-02): o Dapper não traduz uma
    // Expression para SQL.
    private const string Sql = """
        SELECT
            Status,
            COUNT(*) AS Quantidade,
            SUM(CASE WHEN @Agora > Prazo AND Status <> @Resolvido AND Status <> @Fechado THEN 1 ELSE 0 END) AS Atrasados
        FROM Tickets
        GROUP BY Status
        """;

    public async Task<PainelResponse> ConsultarAsync(CancellationToken cancellationToken)
    {
        // Os status vão pelo nome, que é o que a coluna guarda. O Dapper mandaria o enum como número.
        var parametros = new
        {
            Agora = relogio.GetUtcNow(),
            Resolvido = nameof(StatusTicket.Resolvido),
            Fechado = nameof(StatusTicket.Fechado),
        };

        await using var conexao = new SqlConnection(configuracao.GetConnectionString("Default"));

        // O Dapper abre a conexão, e com o mesmo token do comando (RNF-06).
        var grupos = await conexao.QueryAsync<GrupoDeStatus>(
            new CommandDefinition(Sql, parametros, cancellationToken: cancellationToken));

        var grupoPorStatus = grupos.ToDictionary(grupo => grupo.Status);

        // Percorre o enum, e não os grupos, porque o banco não devolve linha para o status sem chamado. O enum está na ordem
        // do fluxo (RN-03).
        var porStatus = Enum.GetValues<StatusTicket>()
            .Select(status => new QuantidadePorStatusResponse(
                status,
                grupoPorStatus.GetValueOrDefault(status.ToString())?.Quantidade ?? 0))
            .ToList();

        return new PainelResponse(porStatus, grupoPorStatus.Values.Sum(grupo => grupo.Atrasados));
    }

    // O Dapper liga cada coluna do SELECT ao parâmetro de mesmo nome.
    private sealed record GrupoDeStatus(string Status, int Quantidade, int Atrasados);
}
