using DeskFlow.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Testcontainers.MsSql;

namespace DeskFlow.IntegrationTests;

// Um contêiner por teste seria lento demais, e um banco só misturaria os dados de um teste com os de outro. Por isso o
// contêiner é um para a execução inteira, e cada teste pede o seu banco, sem precisar esperar a vez.
public static class SqlServerDeTeste
{
    // O Lazy garante um contêiner só, mesmo com vários testes pedindo banco ao mesmo tempo. Ninguém o encerra aqui: o
    // próprio Testcontainers o remove quando o processo dos testes termina.
    private static readonly Lazy<Task<MsSqlContainer>> Conteiner = new(SubirAsync);

    public static async Task<string> CriarBancoAsync()
    {
        var conteiner = await Conteiner.Value;

        var conexao = new SqlConnectionStringBuilder(conteiner.GetConnectionString())
        {
            InitialCatalog = $"DeskFlow_{Guid.NewGuid():N}",
        }.ConnectionString;

        await using var contexto = CriarContexto(conexao);

        // Cria só o banco, vazio. O EnsureCreated criaria também as tabelas, sem passar pelas migrations (RNF-05).
        await contexto.GetService<IRelationalDatabaseCreator>().CreateAsync();

        return conexao;
    }

    public static async Task<string> CriarBancoComTabelasAsync()
    {
        var conexao = await CriarBancoAsync();

        await using var contexto = CriarContexto(conexao);
        await contexto.Database.MigrateAsync();

        return conexao;
    }

    public static AppDbContext CriarContexto(string conexao) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(conexao).Options);

    private static async Task<MsSqlContainer> SubirAsync()
    {
        // A mesma imagem do docker-compose.yml, para que os testes usem o banco do desenvolvimento.
        var conteiner = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

        await conteiner.StartAsync();

        return conteiner;
    }
}
