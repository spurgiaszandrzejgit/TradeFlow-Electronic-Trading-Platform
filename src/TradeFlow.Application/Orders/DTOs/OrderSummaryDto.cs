
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Orders.DTOs
{
    /// <summary>
    /// Represents a lightweight order read model
    /// for paginated order lists.
    /// </summary>
    public sealed record OrderSummaryDto(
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
        DateTimeOffset CreatedAt);
}
