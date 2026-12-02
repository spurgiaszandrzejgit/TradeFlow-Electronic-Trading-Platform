using Microsoft.Extensions.Logging;

namespace TradeFlow.Application.Tests.Fakes
{
    public sealed record LogEntry(
        LogLevel Level,
        EventId EventId,
        string Message,
        Exception? Exception,
        IReadOnlyDictionary<string, object?> Properties);
}