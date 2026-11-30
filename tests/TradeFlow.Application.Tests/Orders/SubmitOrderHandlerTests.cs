
using TradeFlow.Application.Exceptions;
using TradeFlow.Application.Orders.Commands.SubmitOrder;
using TradeFlow.Application.Tests.Fakes;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using Xunit;

namespace TradeFlow.Application.Tests.Orders
{
    public sealed class SubmitOrderHandlerTests
    {
        private readonly FakeOrderRepository _repository;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly SubmitOrderHandler _handler;

        public SubmitOrderHandlerTests()
        {
            _repository = new FakeOrderRepository();
            _unitOfWork = new FakeUnitOfWork();

            _handler = new SubmitOrderHandler(
                _repository,
                _unitOfWork);
        }

        [Fact]
        public async Task HandleAsync_PendingOrder_MarksOrderAsSubmitted()
        {
            // Arrange
            var order = CreateOrder();
            _repository.Seed(order);

            var command = new SubmitOrderCommand(order.Id);

            // Act
            await _handler.HandleAsync(command);

            // Assert
            Assert.Equal(OrderStatus.Submitted, order.Status);
            Assert.False(order.IsTerminal);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(100m, order.RemainingQuantity);
            Assert.Equal(100m, order.ActiveQuantity);
            Assert.Empty(order.Executions);

            Assert.Single(_repository.Orders);
            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(order.Id, _repository.LastRequestedOrderId);
            Assert.Equal(0, _repository.AddCallCount);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_OrderNotFound_ThrowsException()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            var command = new SubmitOrderCommand(orderId);

            // Act
            var exception =
                await Assert.ThrowsAsync<OrderNotFoundException>(
                    () => _handler.HandleAsync(command));

            // Assert
            Assert.Equal(orderId, exception.OrderId);
            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_EmptyOrderId_ThrowsException()
        {
            // Arrange
            var command = new SubmitOrderCommand(Guid.Empty);

            // Act
            await Assert.ThrowsAsync<ArgumentException>(
                () => _handler.HandleAsync(command));

            // Assert
            Assert.Equal(0, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_NullCommand_ThrowsException()
        {
            // Act
            await Assert.ThrowsAsync<ArgumentNullException>(
                () => _handler.HandleAsync(null!));

            // Assert
            Assert.Equal(0, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Theory]
        [InlineData(OrderStatus.Submitted)]
        [InlineData(OrderStatus.PartiallyFilled)]
        [InlineData(OrderStatus.Filled)]
        [InlineData(OrderStatus.Cancelled)]
        [InlineData(OrderStatus.Rejected)]
        public async Task HandleAsync_NonPendingOrder_RejectsSubmission(
            OrderStatus status)
        {
            // Arrange
            var order = CreateOrderWithStatus(status);
            _repository.Seed(order);

            var originalFilledQuantity = order.FilledQuantity;
            var originalExecutionCount = order.Executions.Count;

            var command = new SubmitOrderCommand(order.Id);

            // Act
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(command));

            // Assert
            Assert.Equal(status, order.Status);

            Assert.Equal(
                originalFilledQuantity,
                order.FilledQuantity);

            Assert.Equal(
                originalExecutionCount,
                order.Executions.Count);

            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_CancelledToken_DoesNotModifyOrder()
        {
            // Arrange
            var order = CreateOrder();
            _repository.Seed(order);

            using var cancellationTokenSource =
                new CancellationTokenSource();

            cancellationTokenSource.Cancel();

            var command = new SubmitOrderCommand(order.Id);

            // Act
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _handler.HandleAsync(
                    command,
                    cancellationTokenSource.Token));

            // Assert
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(0, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_RepositoryFailure_DoesNotSaveChanges()
        {
            // Arrange
            var order = CreateOrder();
            _repository.Seed(order);

            var expectedException =
                new InvalidOperationException("Repository failure.");

            _repository.GetByIdException = expectedException;

            var command = new SubmitOrderCommand(order.Id);

            // Act
            var exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(command));

            // Assert
            Assert.Same(expectedException, exception);
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_SaveFailure_PropagatesException()
        {
            // Arrange
            var order = CreateOrder();
            _repository.Seed(order);

            var expectedException =
                new InvalidOperationException("Persistence failure.");

            _unitOfWork.SaveException = expectedException;

            var command = new SubmitOrderCommand(order.Id);

            // Act
            var exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(command));

            // Assert
            Assert.Same(expectedException, exception);
            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);

            // The fake does not implement transactional rollback.
            Assert.Equal(OrderStatus.Submitted, order.Status);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_PropagatesCancellationToken()
        {
            // Arrange
            var order = CreateOrder();
            _repository.Seed(order);

            using var cancellationTokenSource =
                new CancellationTokenSource();

            var token = cancellationTokenSource.Token;

            var command = new SubmitOrderCommand(order.Id);

            // Act
            await _handler.HandleAsync(command, token);

            // Assert
            Assert.Equal(
                token,
                _repository.LastGetByIdCancellationToken);

            Assert.Equal(
                token,
                _unitOfWork.LastCancellationToken);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_MarksSubmittedBeforeSaving()
        {
            // Arrange
            var order = CreateOrder();
            _repository.Seed(order);

            var command = new SubmitOrderCommand(order.Id);

            _unitOfWork.OnSaveChanges = () =>
            {
                Assert.Equal(
                    OrderStatus.Submitted,
                    order.Status);

                Assert.Equal(
                    1,
                    _repository.GetByIdCallCount);
            };

            // Act
            await _handler.HandleAsync(command);

            // Assert
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public void Constructor_NullRepository_ThrowsException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new SubmitOrderHandler(
                    null!,
                    _unitOfWork));
        }

        [Fact]
        public void Constructor_NullUnitOfWork_ThrowsException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new SubmitOrderHandler(
                    _repository,
                    null!));
        }

        private static Order CreateOrder()
        {
            return Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);
        }

        private static Order CreateOrderWithStatus(
            OrderStatus status)
        {
            var order = CreateOrder();

            switch (status)
            {
                case OrderStatus.Pending:
                    break;

                case OrderStatus.Submitted:
                    order.MarkSubmitted();
                    break;

                case OrderStatus.PartiallyFilled:
                    order.MarkSubmitted();

                    order.ApplyExecution(
                        Execution.Create(
                            order.Id,
                            Guid.NewGuid().ToString("N"),
                            40m,
                            150m,
                            DateTimeOffset.UtcNow));

                    break;

                case OrderStatus.Filled:
                    order.MarkSubmitted();

                    order.ApplyExecution(
                        Execution.Create(
                            order.Id,
                            Guid.NewGuid().ToString("N"),
                            100m,
                            150m,
                            DateTimeOffset.UtcNow));

                    break;

                case OrderStatus.Cancelled:
                    order.Cancel();
                    break;

                case OrderStatus.Rejected:
                    order.Reject();
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(status));
            }

            return order;
        }
    }
}

