using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace DeskFlow.IntegrationTests;

// Guarda o que a API registra, para que os testes confiram o que aparece no log e o que nunca pode aparecer.
public sealed class LogDeTeste : ILoggerProvider, ILogger
{
    public ConcurrentQueue<Exception> Erros { get; } = new();

    public ConcurrentQueue<string> Mensagens { get; } = new();

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        // A exceção entra à parte porque o formatter não a inclui, e o texto dela também vai para o log.
        Mensagens.Enqueue($"{formatter(state, exception)} {exception}");

        if (logLevel == LogLevel.Error && exception is not null)
        {
            Erros.Enqueue(exception);
        }
    }

    public void Dispose()
    {
    }
}
