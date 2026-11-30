
using TradeFlow.Application.Common.Models;
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Application.Orders.Queries.GetOrders;

namespace TradeFlow.Application.Abstractions.Persistence
{
    /// <summary>
    /// Provides read-only access to order projections.
    /// </summary>
    public interface IOrderReadRepository
    {
        Task<PagedResult<OrderSummaryDto>> SearchAsync(
            OrderSearchCriteria criteria,
            CancellationToken cancellationToken = default);
    }
}