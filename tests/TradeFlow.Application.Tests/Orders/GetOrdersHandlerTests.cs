
using TradeFlow.Application.Common.Enums;
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Application.Orders.Queries.GetOrders;
using TradeFlow.Application.Tests.Fakes;
using TradeFlow.Domain.Enums;
using Xunit;

namespace TradeFlow.Application.Tests.Orders
{
    public sealed class GetOrdersHandlerTests
    {
        private readonly FakeOrderReadRepository _repository;
        private readonly GetOrdersHandler _handler;

        private static readonly DateTimeOffset BaseTime =
            new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        public GetOrdersHandlerTests()
        {
            _repository = new FakeOrderReadRepository();
            _handler = new GetOrdersHandler(_repository);
        }

        [Fact]
        public async Task HandleAsync_DefaultQuery_ReturnsFirstPage()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery());

            Assert.Equal(5, result.TotalCount);
            Assert.Equal(5, result.Items.Count);
            Assert.Equal(1, result.PageNumber);
            Assert.Equal(20, result.PageSize);
            Assert.Equal(1, result.TotalPages);
            Assert.False(result.HasPreviousPage);
            Assert.False(result.HasNextPage);

            Assert.Equal(1, _repository.SearchCallCount);

            var criteria = Assert.IsType<OrderSearchCriteria>(
                _repository.LastCriteria);

            Assert.Null(criteria.Symbol);
            Assert.Null(criteria.Status);
            Assert.Null(criteria.Side);
            Assert.Null(criteria.Type);

            Assert.Equal(
                SortDirection.Descending,
                criteria.SortDirection);
        }

        [Fact]
        public async Task HandleAsync_SecondPage_ReturnsExpectedItems()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(
                    PageNumber: 2,
                    PageSize: 2));

            Assert.Equal(5, result.TotalCount);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal(2, result.PageNumber);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(3, result.TotalPages);

            Assert.True(result.HasPreviousPage);
            Assert.True(result.HasNextPage);

            var criteria = Assert.IsType<OrderSearchCriteria>(
                _repository.LastCriteria);

            Assert.Equal(2, criteria.Offset);
            Assert.Equal(2, criteria.PageSize);
        }

        [Fact]
        public async Task HandleAsync_LastPage_ReturnsRemainingItems()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(
                    PageNumber: 3,
                    PageSize: 2));

            Assert.Equal(5, result.TotalCount);
            Assert.Single(result.Items);
            Assert.Equal(3, result.PageNumber);
            Assert.Equal(3, result.TotalPages);

            Assert.True(result.HasPreviousPage);
            Assert.False(result.HasNextPage);
        }

        [Fact]
        public async Task HandleAsync_EmptyRepository_ReturnsEmptyResult()
        {
            var result = await _handler.HandleAsync(
                new GetOrdersQuery());

            Assert.Empty(result.Items);
            Assert.Equal(0, result.TotalCount);
            Assert.Equal(1, result.PageNumber);

            Assert.False(result.HasPreviousPage);
            Assert.False(result.HasNextPage);

            Assert.Equal(1, _repository.SearchCallCount);
        }

        [Fact]
        public async Task HandleAsync_PageOutOfRange_ReturnsEmptyItems()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(
                    PageNumber: 10,
                    PageSize: 2));

            Assert.Empty(result.Items);
            Assert.Equal(5, result.TotalCount);
            Assert.Equal(3, result.TotalPages);
            Assert.Equal(10, result.PageNumber);

            Assert.False(result.HasNextPage);
        }

        [Fact]
        public async Task HandleAsync_SymbolFilter_ReturnsMatchingOrders()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(Symbol: "AAPL"));

            Assert.NotEmpty(result.Items);

            Assert.All(result.Items, order =>
                Assert.Equal("AAPL", order.Symbol));

            Assert.Equal(
                "AAPL",
                _repository.LastCriteria!.Symbol);
        }

        [Fact]
        public async Task HandleAsync_StatusFilter_ReturnsMatchingOrders()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(
                    Status: OrderStatus.Submitted));

            Assert.NotEmpty(result.Items);

            Assert.All(result.Items, order =>
                Assert.Equal(OrderStatus.Submitted, order.Status));

            Assert.Equal(
                OrderStatus.Submitted,
                _repository.LastCriteria!.Status);
        }

        [Theory]
        [InlineData(OrderSide.Buy)]
        [InlineData(OrderSide.Sell)]
        public async Task HandleAsync_SideFilter_ReturnsMatchingOrders(
            OrderSide side)
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(Side: side));

            Assert.NotEmpty(result.Items);

            Assert.All(result.Items, order =>
                Assert.Equal(side, order.Side));

            Assert.Equal(side, _repository.LastCriteria!.Side);
        }

        [Theory]
        [InlineData(OrderType.Market)]
        [InlineData(OrderType.Limit)]
        public async Task HandleAsync_TypeFilter_ReturnsMatchingOrders(
            OrderType type)
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(Type: type));

            Assert.NotEmpty(result.Items);

            Assert.All(result.Items, order =>
                Assert.Equal(type, order.Type));

            Assert.Equal(type, _repository.LastCriteria!.Type);
        }

        [Fact]
        public async Task HandleAsync_UnknownSymbol_ReturnsEmptyResult()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(Symbol: "UNKNOWN"));

            Assert.Empty(result.Items);
            Assert.Equal(0, result.TotalCount);
        }

        [Fact]
        public async Task HandleAsync_CombinedFilters_PassesExpectedCriteria()
        {
            SeedOrders();

            var query = new GetOrdersQuery(
                Symbol: "AAPL",
                Status: OrderStatus.Submitted,
                Side: OrderSide.Buy,
                Type: OrderType.Limit);

            var result = await _handler.HandleAsync(query);

            var criteria = Assert.IsType<OrderSearchCriteria>(
                _repository.LastCriteria);

            Assert.Equal("AAPL", criteria.Symbol);
            Assert.Equal(OrderStatus.Submitted, criteria.Status);
            Assert.Equal(OrderSide.Buy, criteria.Side);
            Assert.Equal(OrderType.Limit, criteria.Type);

            Assert.All(result.Items, order =>
            {
                Assert.Equal("AAPL", order.Symbol);
                Assert.Equal(OrderStatus.Submitted, order.Status);
                Assert.Equal(OrderSide.Buy, order.Side);
                Assert.Equal(OrderType.Limit, order.Type);
            });

            Assert.Equal(1, _repository.SearchCallCount);
        }

        [Fact]
        public async Task HandleAsync_AscendingSort_ReturnsOldestOrdersFirst()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(
                    SortDirection: SortDirection.Ascending));

            Assert.Equal(5, result.Items.Count);

            var expected = result.Items
                .OrderBy(order => order.CreatedAt)
                .ThenBy(order => order.Id)
                .Select(order => order.Id)
                .ToArray();

            var actual = result.Items
                .Select(order => order.Id)
                .ToArray();

            Assert.Equal(expected, actual);

            Assert.Equal(
                SortDirection.Ascending,
                _repository.LastCriteria!.SortDirection);
        }

        [Fact]
        public async Task HandleAsync_DescendingSort_ReturnsNewestOrdersFirst()
        {
            SeedOrders();

            var result = await _handler.HandleAsync(
                new GetOrdersQuery(
                    SortDirection: SortDirection.Descending));

            Assert.Equal(5, result.Items.Count);

            var expected = result.Items
                .OrderByDescending(order => order.CreatedAt)
                .ThenByDescending(order => order.Id)
                .Select(order => order.Id)
                .ToArray();

            var actual = result.Items
                .Select(order => order.Id)
                .ToArray();

            Assert.Equal(expected, actual);

            Assert.Equal(
                SortDirection.Descending,
                _repository.LastCriteria!.SortDirection);
        }

        [Fact]
        public async Task HandleAsync_CancellationToken_PassesTokenToRepository()
        {
            using var cancellationTokenSource =
                new CancellationTokenSource();

            var cancellationToken =
                cancellationTokenSource.Token;

            await _handler.HandleAsync(
                new GetOrdersQuery(),
                cancellationToken);

            Assert.Equal(
                cancellationToken,
                _repository.LastCancellationToken);

            Assert.Equal(1, _repository.SearchCallCount);
        }

        [Fact]
        public async Task HandleAsync_CancelledToken_ThrowsOperationCanceledException()
        {
            using var cancellationTokenSource =
                new CancellationTokenSource();

            cancellationTokenSource.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _handler.HandleAsync(
                    new GetOrdersQuery(),
                    cancellationTokenSource.Token));
        }

        [Fact]
        public async Task HandleAsync_RepositoryThrows_PropagatesException()
        {
            var expectedException = new InvalidOperationException(
                "Repository operation failed.");

            _repository.SearchException = expectedException;

            var actualException =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(
                        new GetOrdersQuery()));

            Assert.Same(expectedException, actualException);

            Assert.Equal(1, _repository.SearchCallCount);
        }

        private void SeedOrders()
        {
            _repository.Seed(
                CreateOrder(
                    1, "AAPL", OrderSide.Buy,
                    OrderType.Limit, OrderStatus.Submitted),

                CreateOrder(
                    2, "MSFT", OrderSide.Sell,
                    OrderType.Market, OrderStatus.Filled),

                CreateOrder(
                    3, "AAPL", OrderSide.Sell,
                    OrderType.Limit, OrderStatus.Submitted),

                CreateOrder(
                    4, "TSLA", OrderSide.Buy,
                    OrderType.Market, OrderStatus.Cancelled),

                CreateOrder(
                    5, "AAPL", OrderSide.Buy,
                    OrderType.Limit, OrderStatus.Filled));
        }

        private static OrderSummaryDto CreateOrder(
            int number,
            string symbol,
            OrderSide side,
            OrderType type,
            OrderStatus status)
        {
            const decimal quantity = 100m;
            const decimal executionPrice = 150m;

            var filledQuantity = status == OrderStatus.Filled
                ? quantity
                : 0m;

            var remainingQuantity = quantity - filledQuantity;

            var isTerminal = status is
                OrderStatus.Filled or
                OrderStatus.Cancelled;

            var activeQuantity = isTerminal
                ? 0m
                : remainingQuantity;

            var totalExecutedValue =
                filledQuantity * executionPrice;

            decimal? averageExecutionPrice = filledQuantity > 0
                ? totalExecutedValue / filledQuantity
                : null;

            return new OrderSummaryDto(
                Id: Guid.Parse(
                    $"00000000-0000-0000-0000-{number:D12}"),
                Symbol: symbol,
                Side: side,
                Type: type,
                Status: status,
                Quantity: quantity,
                LimitPrice: type == OrderType.Limit ? 150m : null,
                FilledQuantity: filledQuantity,
                RemainingQuantity: remainingQuantity,
                ActiveQuantity: activeQuantity,
                TotalExecutedValue: totalExecutedValue,
                AverageExecutionPrice: averageExecutionPrice,
                IsTerminal: isTerminal,
                CreatedAt: BaseTime.AddMinutes(number - 1));
        }

        [Fact]
        public async Task HandleAsync_FilledOrder_PreservesExecutionData()
        {
            var expected = CreateOrder(
                1,
                "AAPL",
                OrderSide.Buy,
                OrderType.Limit,
                OrderStatus.Filled);

            _repository.Seed(expected);

            var result = await _handler.HandleAsync(
                new GetOrdersQuery());

            var actual = Assert.Single(result.Items);

            Assert.Equal(expected, actual);

            Assert.Equal(100m, actual.Quantity);
            Assert.Equal(100m, actual.FilledQuantity);
            Assert.Equal(0m, actual.RemainingQuantity);
            Assert.Equal(0m, actual.ActiveQuantity);
            Assert.Equal(15000m, actual.TotalExecutedValue);
            Assert.Equal(150m, actual.AverageExecutionPrice);
            Assert.True(actual.IsTerminal);
        }
    }
}
