
using TradeFlow.Application.Exceptions;
using TradeFlow.Application.Orders.Queries.GetOrder;
using TradeFlow.Application.Tests.Fakes;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using Xunit;

namespace TradeFlow.Application.Tests.Orders
{
    public sealed class GetOrderHandlerTests
    {
        private readonly FakeOrderRepository _repository;
        private readonly GetOrderHandler _handler;

        private static readonly DateTimeOffset ExecutionTime =
            new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        public GetOrderHandlerTests()
        {
            _repository = new FakeOrderRepository();
            _handler = new GetOrderHandler(_repository);
        }

        [Fact]
        public async Task HandleAsync_PendingMarketOrder_ReturnsDto()
        {
            // Arrange
            var order = CreateOrder();
            var query = new GetOrderQuery(order.Id);

            // Act
            var result = await _handler.HandleAsync(query);

            // Assert
            Assert.Equal(order.Id, result.Id);
            Assert.Equal("AAPL", result.Symbol);
            Assert.Equal(OrderSide.Buy, result.Side);
            Assert.Equal(OrderType.Market, result.Type);
            Assert.Equal(OrderStatus.Pending, result.Status);

            Assert.Equal(100m, result.Quantity);
            Assert.Null(result.LimitPrice);
            Assert.Equal(0m, result.FilledQuantity);
            Assert.Equal(100m, result.RemainingQuantity);
            Assert.Equal(100m, result.ActiveQuantity);
            Assert.Equal(0m, result.TotalExecutedValue);
            Assert.Null(result.AverageExecutionPrice);
            Assert.False(result.IsTerminal);
            Assert.Equal(order.CreatedAt, result.CreatedAt);
            Assert.Empty(result.Executions);

            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(order.Id, _repository.LastRequestedOrderId);
            Assert.Equal(0, _repository.AddCallCount);
        }

        [Fact]
        public async Task HandleAsync_LimitOrder_MapsLimitPrice()
        {
            var order = Order.Create(
                "MSFT",
                OrderSide.Sell,
                OrderType.Limit,
                50m,
                420m);

            _repository.Seed(order);

            var result = await _handler.HandleAsync(
                new GetOrderQuery(order.Id));

            Assert.Equal("MSFT", result.Symbol);
            Assert.Equal(OrderSide.Sell, result.Side);
            Assert.Equal(OrderType.Limit, result.Type);
            Assert.Equal(50m, result.Quantity);
            Assert.Equal(420m, result.LimitPrice);
        }

        [Fact]
        public async Task HandleAsync_PartiallyFilledOrder_MapsTotals()
        {
            var order = CreateOrder();
            order.MarkSubmitted();

            ApplyExecution(order, "EXEC-001", 40m, 150m);
            ApplyExecution(order, "EXEC-002", 30m, 151m);

            var result = await _handler.HandleAsync(
                new GetOrderQuery(order.Id));

            Assert.Equal(
                OrderStatus.PartiallyFilled,
                result.Status);

            Assert.Equal(70m, result.FilledQuantity);
            Assert.Equal(30m, result.RemainingQuantity);
            Assert.Equal(30m, result.ActiveQuantity);
            Assert.Equal(10530m, result.TotalExecutedValue);

            Assert.Equal(
                10530m / 70m,
                result.AverageExecutionPrice);

            Assert.Equal(2, result.Executions.Count);
            Assert.False(result.IsTerminal);
        }

        [Fact]
        public async Task HandleAsync_FilledOrder_MapsTerminalState()
        {
            var order = CreateOrder();
            order.MarkSubmitted();

            ApplyExecution(order, "EXEC-001", 100m, 150m);

            var result = await _handler.HandleAsync(
                new GetOrderQuery(order.Id));

            Assert.Equal(OrderStatus.Filled, result.Status);
            Assert.Equal(100m, result.FilledQuantity);
            Assert.Equal(0m, result.RemainingQuantity);
            Assert.Equal(0m, result.ActiveQuantity);
            Assert.Equal(15000m, result.TotalExecutedValue);
            Assert.Equal(150m, result.AverageExecutionPrice);
            Assert.True(result.IsTerminal);
        }

        [Fact]
        public async Task HandleAsync_CancelledOrder_PreservesExecutionData()
        {
            var order = CreateOrder();
            order.MarkSubmitted();

            ApplyExecution(order, "EXEC-001", 40m, 150m);

            order.Cancel();

            var result = await _handler.HandleAsync(
                new GetOrderQuery(order.Id));

            Assert.Equal(OrderStatus.Cancelled, result.Status);
            Assert.Equal(40m, result.FilledQuantity);
            Assert.Equal(60m, result.RemainingQuantity);
            Assert.Equal(0m, result.ActiveQuantity);
            Assert.Equal(6000m, result.TotalExecutedValue);
            Assert.Equal(150m, result.AverageExecutionPrice);
            Assert.True(result.IsTerminal);
            Assert.Single(result.Executions);
        }

        [Fact]
        public async Task HandleAsync_RejectedOrder_MapsTerminalState()
        {
            var order = CreateOrder();
            order.Reject();

            var result = await _handler.HandleAsync(
                new GetOrderQuery(order.Id));

            Assert.Equal(OrderStatus.Rejected, result.Status);
            Assert.Equal(0m, result.FilledQuantity);
            Assert.Equal(100m, result.RemainingQuantity);
            Assert.Equal(0m, result.ActiveQuantity);
            Assert.True(result.IsTerminal);
            Assert.Null(result.AverageExecutionPrice);
            Assert.Empty(result.Executions);
        }

        [Fact]
        public async Task HandleAsync_OrderWithExecution_MapsExecutionDetails()
        {
            var order = CreateOrder();
            order.MarkSubmitted();

            ApplyExecution(order, "EXEC-001", 40m, 150m);

            var original = Assert.Single(order.Executions);

            var result = await _handler.HandleAsync(
                new GetOrderQuery(order.Id));

            var execution = Assert.Single(result.Executions);

            Assert.Equal(original.Id, execution.Id);

            Assert.Equal(
                original.ExternalExecutionId,
                execution.ExternalExecutionId);

            Assert.Equal(40m, execution.Quantity);
            Assert.Equal(150m, execution.Price);
            Assert.Equal(6000m, execution.NotionalValue);
            Assert.Equal(ExecutionTime, execution.ExecutedAt);
        }

        [Fact]
        public async Task HandleAsync_ReturnedDto_IsIndependentSnapshot()
        {
            var order = CreateOrder();
            order.MarkSubmitted();

            ApplyExecution(order, "EXEC-001", 40m, 150m);

            var result = await _handler.HandleAsync(
                new GetOrderQuery(order.Id));

            // Modify the aggregate after the query.
            ApplyExecution(order, "EXEC-002", 60m, 151m);

            Assert.Equal(OrderStatus.Filled, order.Status);
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Equal(2, order.Executions.Count);

            // The previously returned DTO remains unchanged.
            Assert.Equal(
                OrderStatus.PartiallyFilled,
                result.Status);

            Assert.Equal(40m, result.FilledQuantity);
            Assert.Equal(60m, result.RemainingQuantity);
            Assert.Equal(150m, result.AverageExecutionPrice);
            Assert.Single(result.Executions);
        }

        [Fact]
        public async Task HandleAsync_ValidQuery_DoesNotModifyAggregate()
        {
            var order = CreateOrder();
            order.MarkSubmitted();

            ApplyExecution(order, "EXEC-001", 40m, 150m);

            var originalExecution = Assert.Single(order.Executions);
            var originalStatus = order.Status;
            var originalFilledQuantity = order.FilledQuantity;
            var originalCreatedAt = order.CreatedAt;

            var query = new GetOrderQuery(order.Id);

            await _handler.HandleAsync(query);
            await _handler.HandleAsync(query);

            Assert.Equal(originalStatus, order.Status);

            Assert.Equal(
                originalFilledQuantity,
                order.FilledQuantity);

            Assert.Equal(originalCreatedAt, order.CreatedAt);

            Assert.Same(
                originalExecution,
                Assert.Single(order.Executions));

            Assert.Equal(2, _repository.GetByIdCallCount);
            Assert.Equal(0, _repository.AddCallCount);
            Assert.Single(_repository.Orders);
        }

        [Fact]
        public async Task HandleAsync_OrderNotFound_ThrowsException()
        {
            var orderId = Guid.NewGuid();
            var query = new GetOrderQuery(orderId);

            var exception =
                await Assert.ThrowsAsync<OrderNotFoundException>(
                    () => _handler.HandleAsync(query));

            Assert.Equal(orderId, exception.OrderId);
            Assert.Equal(1, _repository.GetByIdCallCount);
        }

        [Fact]
        public async Task HandleAsync_EmptyOrderId_ThrowsException()
        {
            var query = new GetOrderQuery(Guid.Empty);

            await Assert.ThrowsAsync<ArgumentException>(
                () => _handler.HandleAsync(query));

            Assert.Equal(0, _repository.GetByIdCallCount);
        }

        [Fact]
        public async Task HandleAsync_NullQuery_ThrowsException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(
                () => _handler.HandleAsync(null!));

            Assert.Equal(0, _repository.GetByIdCallCount);
        }

        [Fact]
        public async Task HandleAsync_CancelledToken_DoesNotLoadOrder()
        {
            var order = CreateOrder();

            using var source = new CancellationTokenSource();
            source.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _handler.HandleAsync(
                    new GetOrderQuery(order.Id),
                    source.Token));

            Assert.Equal(0, _repository.GetByIdCallCount);
        }

        [Fact]
        public async Task HandleAsync_ValidQuery_PropagatesCancellationToken()
        {
            var order = CreateOrder();

            using var source = new CancellationTokenSource();

            await _handler.HandleAsync(
                new GetOrderQuery(order.Id),
                source.Token);

            Assert.Equal(
                source.Token,
                _repository.LastGetByIdCancellationToken);
        }

        [Fact]
        public async Task HandleAsync_RepositoryFailure_PropagatesException()
        {
            var order = CreateOrder();

            var expectedException =
                new InvalidOperationException("Repository failure.");

            _repository.GetByIdException = expectedException;

            var exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(
                        new GetOrderQuery(order.Id)));

            Assert.Same(expectedException, exception);
            Assert.Equal(1, _repository.GetByIdCallCount);
        }

        [Fact]
        public void Constructor_NullRepository_ThrowsException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new GetOrderHandler(null!));
        }

        private Order CreateOrder()
        {
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            _repository.Seed(order);

            return order;
        }

        private static void ApplyExecution(
            Order order,
            string externalExecutionId,
            decimal quantity,
            decimal price)
        {
            var execution = Execution.Create(
                order.Id,
                externalExecutionId,
                quantity,
                price,
                ExecutionTime);

            order.ApplyExecution(execution);
        }
    }
}

