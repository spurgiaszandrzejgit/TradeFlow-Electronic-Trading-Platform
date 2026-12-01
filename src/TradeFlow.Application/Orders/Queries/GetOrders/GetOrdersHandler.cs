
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
        private const int MaxPageSize = 100;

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

            if (query.PageNumber <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(query.PageNumber));
            }

            if (query.PageSize <= 0 ||
                query.PageSize > MaxPageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(query.PageSize),
                    $"Page size must be between 1 and {MaxPageSize}.");
            }

            var offset =
                ((long)query.PageNumber - 1) * query.PageSize;

            if (offset > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(query.PageNumber),
                    "The requested page offset is too large.");
            }

            if (query.Status.HasValue &&
                !Enum.IsDefined(query.Status.Value))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(query.Status));
            }

            if (query.Side.HasValue &&
                !Enum.IsDefined(query.Side.Value))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(query.Side));
            }

            if (query.Type.HasValue &&
                !Enum.IsDefined(query.Type.Value))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(query.Type));
            }

            if (!Enum.IsDefined(query.SortDirection))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(query.SortDirection));
            }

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
