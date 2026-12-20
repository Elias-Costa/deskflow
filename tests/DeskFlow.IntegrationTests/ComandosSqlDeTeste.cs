using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DeskFlow.IntegrationTests;

// Guarda o SQL que a API manda para o banco, para que os testes contem os comandos e confiram as colunas lidas.
public sealed class ComandosSqlDeTeste : DbCommandInterceptor
{
    public ConcurrentQueue<string> Textos { get; } = new();

    // Todo comando passa por aqui já com o texto pronto, seja leitura ou gravação. Os outros métodos do interceptor
    // separam cada forma de executar, e esquecer uma delas deixaria comandos fora da conta.
    public override DbCommand CommandInitialized(CommandEndEventData eventData, DbCommand result)
    {
        Textos.Enqueue(result.CommandText);

        return result;
    }
}
