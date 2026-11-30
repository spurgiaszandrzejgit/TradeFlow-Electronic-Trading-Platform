
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Common.Enums;
using TradeFlow.Application.Common.Models;
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Application.Orders.Queries.GetOrders;

namespace TradeFlow.Application.Tests.Fakes
{
    internal sealed class FakeOrderReadRepository
        : IOrderReadRepository
    {
        private readonly List<OrderSummaryDto> _orders = new();

        public int SearchCallCount { get; private set; }

        public OrderSearchCriteria? LastCriteria
        {
            get;
            private set;
        }

        public CancellationToken LastCancellationToken
        {
            get;
            private set;
        }

        public Exception? SearchException { get; set; }

        public void Seed(params OrderSummaryDto[] orders)
        {
            ArgumentNullException.ThrowIfNull(orders);

            _orders.AddRange(orders);
        }

        public Task<PagedResult<OrderSummaryDto>> SearchAsync(
            OrderSearchCriteria criteria,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SearchCallCount++;
            LastCriteria = criteria;
            LastCancellationToken = cancellationToken;

            if (SearchException is not null)
            {
                return Task.FromException<
                    PagedResult<OrderSummaryDto>>(
                        SearchException);
            }

            IEnumerable<OrderSummaryDto> query = _orders;

            if (criteria.Symbol is not null)
            {
                query = query.Where(
                    order => order.Symbol == criteria.Symbol);
            }

            if (criteria.Status.HasValue)
            {
                query = query.Where(
                    order => order.Status == criteria.Status.Value);
            }

            if (criteria.Side.HasValue)
            {
                query = query.Where(
                    order => order.Side == criteria.Side.Value);
            }

            if (criteria.Type.HasValue)
            {
                query = query.Where(
                    order => order.Type == criteria.Type.Value);
            }

            var totalCount = query.Count();

            query = criteria.SortDirection ==
                SortDirection.Ascending
                ? query
                    .OrderBy(order => order.CreatedAt)
                    .ThenBy(order => order.Id)
                : query
                    .OrderByDescending(order => order.CreatedAt)
                    .ThenByDescending(order => order.Id);

            var items = query
                .Skip(criteria.Offset)
                .Take(criteria.PageSize)
                .ToList();

            var result = new PagedResult<OrderSummaryDto>(
                items,
                criteria.PageNumber,
                criteria.PageSize,
                totalCount);

            return Task.FromResult(result);
        }
    }
}

