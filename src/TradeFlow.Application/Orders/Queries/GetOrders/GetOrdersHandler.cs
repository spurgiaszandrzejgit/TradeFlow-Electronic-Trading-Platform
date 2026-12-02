using MediatR;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Common.Models;
using TradeFlow.Application.Orders.DTOs;

namespace TradeFlow.Application.Orders.Queries.GetOrders
{
    /// <summary>
    /// Retrieves a filtered and paginated list of orders.
    /// </summary>
    public sealed class GetOrdersHandler
        : IRequestHandler<
            GetOrdersQuery,
            PagedResult<OrderSummaryDto>>
    {
        private readonly IOrderReadRepository _orderReadRepository;

        public GetOrdersHandler(
            IOrderReadRepository orderReadRepository)
        {
            ArgumentNullException.ThrowIfNull(orderReadRepository);

            _orderReadRepository = orderReadRepository;
        }

        public async Task<PagedResult<OrderSummaryDto>> Handle(
            GetOrdersQuery query,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(query);

            cancellationToken.ThrowIfCancellationRequested();

            var symbol = string.IsNullOrWhiteSpace(query.Symbol)
                ? null
                : query.Symbol.Trim().ToUpperInvariant();

            var criteria = new OrderSearchCriteria(
                query.PageNumber,
                query.PageSize,
                symbol,
                query.Status,
                query.Side,
                query.Type,
                query.SortDirection);

            var result = await _orderReadRepository.SearchAsync(
                criteria,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            return result;
        }
    }
}