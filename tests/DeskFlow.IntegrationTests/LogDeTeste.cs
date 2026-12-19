using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace DeskFlow.IntegrationTests;

// Guarda só as exceções registradas como erro, que é o que os testes conferem.
public sealed class LogDeTeste : ILoggerProvider, ILogger
{
    public ConcurrentQueue<Exception> Erros { get; } = new();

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
        if (logLevel == LogLevel.Error && exception is not null)
        {
            Erros.Enqueue(exception);
        }
    }

    public void Dispose()
    {
    }
}
