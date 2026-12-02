
using Microsoft.Extensions.Logging;

namespace TradeFlow.Application.Tests.Fakes
{
    public sealed class FakeLogger<T> : ILogger<T>
    {
        private readonly List<LogEntry> _entries = new();

        public IReadOnlyList<LogEntry> Entries =>
            _entries.AsReadOnly();

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel != LogLevel.None;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var properties =
                new Dictionary<string, object?>();

            if (state is IEnumerable<
                KeyValuePair<string, object?>> structuredState)
            {
                foreach (var property in structuredState)
                {
                    properties[property.Key] = property.Value;
                }
            }

            var entry = new LogEntry(
                Level: logLevel,
                EventId: eventId,
                Message: formatter(state, exception),
                Exception: exception,
                Properties: properties);

            _entries.Add(entry);
        }
    }
}
