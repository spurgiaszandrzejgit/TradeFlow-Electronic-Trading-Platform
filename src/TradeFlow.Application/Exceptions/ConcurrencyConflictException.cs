
namespace TradeFlow.Application.Exceptions;

public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(Exception innerException)
        : base(
            "The operation conflicts with a concurrent update.",
            innerException)
    {
    }
}

