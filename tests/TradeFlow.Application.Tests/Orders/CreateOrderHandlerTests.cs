
using TradeFlow.Application.Orders.Commands.CreateOrder;
using TradeFlow.Application.Tests.Fakes;
using TradeFlow.Domain.Enums;
using Xunit;

namespace TradeFlow.Application.Tests.Orders
{
    public sealed class CreateOrderHandlerTests
    {
        private readonly FakeOrderRepository _repository;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly CreateOrderHandler _handler;

        public CreateOrderHandlerTests()
        {
            _repository = new FakeOrderRepository();
            _unitOfWork = new FakeUnitOfWork();

            _handler = new CreateOrderHandler(
                _repository,
                _unitOfWork);
        }

        [Fact]
        public async Task HandleAsync_ValidMarketOrder_CreatesOrder()
        {
            // Arrange
            var command = new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            // Act
            var orderId = await _handler.HandleAsync(command);

            // Assert
            var order = Assert.Single(_repository.Orders);

            Assert.NotEqual(Guid.Empty, orderId);
            Assert.Equal(orderId, order.Id);
            Assert.Equal("AAPL", order.Symbol);
            Assert.Equal(OrderSide.Buy, order.Side);
            Assert.Equal(OrderType.Market, order.Type);
            Assert.Equal(100m, order.Quantity);
            Assert.Null(order.LimitPrice);
            Assert.Equal(OrderStatus.Pending, order.Status);

            Assert.Equal(1, _repository.AddCallCount);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_ValidLimitOrder_CreatesOrder()
        {
            // Arrange
            var command = new CreateOrderCommand(
                "MSFT",
                OrderSide.Sell,
                OrderType.Limit,
                50m,
                420m);

            // Act
            var orderId = await _handler.HandleAsync(command);

            // Assert
            var order = Assert.Single(_repository.Orders);

            Assert.Equal(orderId, order.Id);
            Assert.Equal("MSFT", order.Symbol);
            Assert.Equal(OrderSide.Sell, order.Side);
            Assert.Equal(OrderType.Limit, order.Type);
            Assert.Equal(50m, order.Quantity);
            Assert.Equal(420m, order.LimitPrice);
            Assert.Equal(OrderStatus.Pending, order.Status);

            Assert.Equal(1, _repository.AddCallCount);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_InvalidQuantity_DoesNotPersistOrder()
        {
            // Arrange
            var command = new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                0m);

            // Act
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => _handler.HandleAsync(command));

            // Assert
            Assert.Empty(_repository.Orders);
            Assert.Equal(0, _repository.AddCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_InvalidLimitPrice_DoesNotPersistOrder()
        {
            // Arrange
            var command = new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Limit,
                100m,
                null);

            // Act
            await Assert.ThrowsAsync<ArgumentException>(
                () => _handler.HandleAsync(command));

            // Assert
            Assert.Empty(_repository.Orders);
            Assert.Equal(0, _repository.AddCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_NullCommand_ThrowsException()
        {
            // Act
            await Assert.ThrowsAsync<ArgumentNullException>(
                () => _handler.HandleAsync(null!));

            // Assert
            Assert.Empty(_repository.Orders);
            Assert.Equal(0, _repository.AddCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_CancelledToken_DoesNotPersistOrder()
        {
            // Arrange
            using var cancellationTokenSource =
                new CancellationTokenSource();

            cancellationTokenSource.Cancel();

            var command = new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            // Act
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _handler.HandleAsync(
                    command,
                    cancellationTokenSource.Token));

            // Assert
            Assert.Empty(_repository.Orders);
            Assert.Equal(0, _repository.AddCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_RepositoryFailure_DoesNotSaveChanges()
        {
            // Arrange
            var command = new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            var expectedException =
                new InvalidOperationException("Repository failure.");

            _repository.AddException = expectedException;

            // Act
            var exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(command));

            // Assert
            Assert.Same(expectedException, exception);
            Assert.Empty(_repository.Orders);
            Assert.Equal(1, _repository.AddCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_SaveFailure_PropagatesException()
        {
            // Arrange
            var command = new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            var expectedException =
                new InvalidOperationException("Persistence failure.");

            _unitOfWork.SaveException = expectedException;

            // Act
            var exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(command));

            // Assert
            Assert.Same(expectedException, exception);
            Assert.Single(_repository.Orders);
            Assert.Equal(1, _repository.AddCallCount);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_PropagatesCancellationToken()
        {
            // Arrange
            using var cancellationTokenSource =
                new CancellationTokenSource();

            var token = cancellationTokenSource.Token;

            var command = new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            // Act
            await _handler.HandleAsync(command, token);

            // Assert
            Assert.Equal(token, _repository.LastCancellationToken);
            Assert.Equal(token, _unitOfWork.LastCancellationToken);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_AddsOrderBeforeSaving()
        {
            // Arrange
            var command = new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            _unitOfWork.OnSaveChanges = () =>
            {
                Assert.Single(_repository.Orders);
                Assert.Equal(1, _repository.AddCallCount);
            };

            // Act
            await _handler.HandleAsync(command);

            // Assert
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public void Constructor_NullRepository_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new CreateOrderHandler(
                    null!,
                    _unitOfWork));
        }

        [Fact]
        public void Constructor_NullUnitOfWork_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new CreateOrderHandler(
                    _repository,
                    null!));
        }
    }
}
