
using MediatR;
using TradeFlow.Application.Common.Enums;
using TradeFlow.Application.Common.Models;
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Orders.Queries.GetOrders
{
    /// <summary>
    /// Requests a filtered and paginated list of orders.
    /// </summary>
    public sealed record GetOrdersQuery(
        int PageNumber = 1,
        int PageSize = 20,
        string? Symbol = null,
        OrderStatus? Status = null,
        OrderSide? Side = null,
        OrderType? Type = null,
        SortDirection SortDirection = SortDirection.Descending)
        : IRequest<PagedResult<OrderSummaryDto>>;
}