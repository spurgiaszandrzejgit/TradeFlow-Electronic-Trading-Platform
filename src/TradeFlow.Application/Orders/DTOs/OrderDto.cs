
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Orders.DTOs
{
    /// <summary>
    /// Represents a read-only snapshot of an order
    /// and its associated executions.
    /// </summary>
    public sealed record OrderDto(
        Guid Id,
        string Symbol,
        OrderSide Side,
        OrderType Type,
        OrderStatus Status,
        decimal Quantity,
        decimal? LimitPrice,
        decimal FilledQuantity,
        decimal RemainingQuantity,
        decimal ActiveQuantity,
        decimal TotalExecutedValue,
        decimal? AverageExecutionPrice,
        bool IsTerminal,
        DateTimeOffset CreatedAt,
        IReadOnlyCollection<ExecutionDto> Executions);
}

