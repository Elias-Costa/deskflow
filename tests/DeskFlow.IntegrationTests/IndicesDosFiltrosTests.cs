using Microsoft.EntityFrameworkCore;

namespace DeskFlow.IntegrationTests;

public class IndicesDosFiltrosTests
{
    // Lê as tabelas de sistema do SQL Server, e não o modelo do EF Core, porque o que vale é o índice que existe no banco.
    // Cada linha traz as colunas de um índice, na ordem dele. O EF Core exige que a coluna do resultado se chame Value.
    private const string ColunasDeCadaIndice =
        """
        SELECT STRING_AGG(CONCAT(coluna.name, IIF(chave.is_descending_key = 1, ' DESC', '')), ', ')
            WITHIN GROUP (ORDER BY chave.key_ordinal) AS Value
        FROM sys.index_columns AS chave
        JOIN sys.columns AS coluna
            ON coluna.object_id = chave.object_id AND coluna.column_id = chave.column_id
        WHERE chave.object_id = OBJECT_ID('Tickets')
        GROUP BY chave.index_id
        """;

    [Fact]
    public async Task O_banco_tem_um_indice_para_cada_filtro_da_lista()
    {
        var conexao = await SqlServerDeTeste.CriarBancoComTabelasAsync();
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        var indices = await contexto.Database.SqlQueryRaw<string>(ColunasDeCadaIndice).ToListAsync();

        Assert.Contains("Status", indices);
        Assert.Contains("Modulo", indices);
        Assert.Contains("Prioridade DESC, Prazo", indices);
        Assert.Contains("Prazo", indices);
    }
}
