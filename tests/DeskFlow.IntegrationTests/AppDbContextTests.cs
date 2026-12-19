using Microsoft.EntityFrameworkCore;

namespace DeskFlow.IntegrationTests;

public class AppDbContextTests
{
    [Fact]
    public async Task O_contexto_conecta_no_sql_server_2022()
    {
        var conexao = await SqlServerDeTeste.CriarBancoAsync();
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        await contexto.Database.OpenConnectionAsync();

        // 16 é o número da versão 2022: o servidor não informa o ano.
        Assert.StartsWith("16.", contexto.Database.GetDbConnection().ServerVersion);
    }
}
