
using TradeFlow.Application.Common.Enums;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Orders.Queries.GetOrders
{
    /// <summary>
    /// Represents validated search parameters
    /// for the order read repository.
    /// </summary>
    public sealed record OrderSearchCriteria(
        int PageNumber,
        int PageSize,
        string? Symbol,
        OrderStatus? Status,
        OrderSide? Side,
        OrderType? Type,
        SortDirection SortDirection)
    {
        public int Offset =>
            checked((PageNumber - 1) * PageSize);
    }
}
