
namespace TradeFlow.Application.Orders.DTOs
{
    /// <summary>
    /// Represents a read-only snapshot of an order execution.
    /// </summary>
    public sealed record ExecutionDto(
        Guid Id,
        string ExternalExecutionId,
        decimal Quantity,
        decimal Price,
        decimal NotionalValue,
        DateTimeOffset ExecutedAt);
}
