using Microsoft.Extensions.Logging;
using MoveAndMute.Infrastructure.Persistence;

namespace MoveAndMute.Api.Logging;

public sealed class DatabaseLogProvider(DataLogQueue queue) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new DatabaseLogger(categoryName, queue);
    public void Dispose() { }

    private sealed class DatabaseLogger(string category, DataLogQueue queue) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            string message;
            try { message = formatter(state, exception); }
            catch { return; }

            // Do not persist structured scopes/state: they can contain tokens or request payloads.
            // The normal Console provider remains the fallback if the bounded queue is full.
            queue.TryWrite(new DataLog
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                Level = logLevel.ToString(),
                Category = category.Length <= 256 ? category : category[..256],
                EventId = eventId.Id,
                Message = message,
                Exception = exception?.ToString()
            });
        }
    }
}
