
using TradeFlow.Application.Exceptions;
using TradeFlow.Application.Orders.Commands.ProcessExecution;
using TradeFlow.Application.Tests.Fakes;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using Xunit;

namespace TradeFlow.Application.Tests.Orders
{
    public sealed class ProcessExecutionHandlerTests
    {
        private readonly FakeOrderRepository _repository;
        private readonly FakeUnitOfWork _unitOfWork;
        private readonly ProcessExecutionHandler _handler;

        private static readonly DateTimeOffset ExecutionTime =
            new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        public ProcessExecutionHandlerTests()
        {
            _repository = new FakeOrderRepository();
            _unitOfWork = new FakeUnitOfWork();

            _handler = new ProcessExecutionHandler(
                _repository,
                _unitOfWork);
        }

        [Fact]
        public async Task HandleAsync_PartialExecution_UpdatesOrder()
        {
            // Arrange
            var order = CreateSubmittedOrder();
            var command = CreateCommand(order);

            // Act
            await _handler.HandleAsync(command);

            // Assert
            Assert.Equal(OrderStatus.PartiallyFilled, order.Status);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(60m, order.RemainingQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
            Assert.Equal(150m, order.AverageExecutionPrice);

            var execution = Assert.Single(order.Executions);

            Assert.Equal(order.Id, execution.OrderId);
            Assert.Equal(command.ExternalExecutionId,
                execution.ExternalExecutionId);
            Assert.Equal(command.Quantity, execution.Quantity);
            Assert.Equal(command.Price, execution.Price);
            Assert.Equal(command.ExecutedAt, execution.ExecutedAt);

            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(order.Id, _repository.LastRequestedOrderId);
            Assert.Equal(0, _repository.AddCallCount);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_FullExecution_FillsOrder()
        {
            var order = CreateSubmittedOrder();

            var command = CreateCommand(
                order,
                quantity: 100m);

            await _handler.HandleAsync(command);

            Assert.Equal(OrderStatus.Filled, order.Status);
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Equal(0m, order.RemainingQuantity);
            Assert.Equal(0m, order.ActiveQuantity);
            Assert.True(order.IsTerminal);
            Assert.Single(order.Executions);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_MultipleExecutions_UpdatesTotals()
        {
            var order = CreateSubmittedOrder();

            await _handler.HandleAsync(
                CreateCommand(order, "EXEC-001", 40m, 150m));

            await _handler.HandleAsync(
                CreateCommand(order, "EXEC-002", 30m, 151m));

            await _handler.HandleAsync(
                CreateCommand(order, "EXEC-003", 30m, 152m));

            Assert.Equal(OrderStatus.Filled, order.Status);
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Equal(0m, order.RemainingQuantity);
            Assert.Equal(15090m, order.TotalExecutedValue);
            Assert.Equal(150.90m, order.AverageExecutionPrice);
            Assert.Equal(3, order.Executions.Count);
            Assert.Equal(3, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_IdenticalDuplicate_DoesNotSaveAgain()
        {
            var order = CreateSubmittedOrder();
            var command = CreateCommand(order);

            await _handler.HandleAsync(command);
            await _handler.HandleAsync(command);

            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
            Assert.Equal(OrderStatus.PartiallyFilled, order.Status);
            Assert.Equal(2, _repository.GetByIdCallCount);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_DuplicateAfterFill_DoesNotSaveAgain()
        {
            var order = CreateSubmittedOrder();

            var command = CreateCommand(
                order,
                quantity: 100m);

            await _handler.HandleAsync(command);
            await _handler.HandleAsync(command);

            Assert.Equal(OrderStatus.Filled, order.Status);
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Single(order.Executions);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Theory]
        [InlineData("Quantity")]
        [InlineData("Price")]
        [InlineData("ExecutedAt")]
        public async Task HandleAsync_ConflictingDuplicate_ThrowsException(
            string conflictingField)
        {
            var order = CreateSubmittedOrder();
            var original = CreateCommand(order);

            await _handler.HandleAsync(original);

            var conflicting = conflictingField switch
            {
                "Quantity" => original with { Quantity = 50m },
                "Price" => original with { Price = 151m },
                "ExecutedAt" => original with
                {
                    ExecutedAt = original.ExecutedAt.AddSeconds(1)
                },
                _ => throw new ArgumentOutOfRangeException(
                    nameof(conflictingField))
            };

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(conflicting));

            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Theory]
        [InlineData(OrderStatus.Pending)]
        [InlineData(OrderStatus.Cancelled)]
        [InlineData(OrderStatus.Rejected)]
        public async Task HandleAsync_InvalidOrderState_RejectsExecution(
            OrderStatus status)
        {
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            switch (status)
            {
                case OrderStatus.Pending:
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

            _repository.Seed(order);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(CreateCommand(order)));

            Assert.Equal(status, order.Status);
            Assert.Empty(order.Executions);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Theory]
        [InlineData("OrderId")]
        [InlineData("ExternalExecutionId")]
        [InlineData("Quantity")]
        [InlineData("Price")]
        [InlineData("ExecutedAt")]
        public async Task HandleAsync_InvalidExecutionData_DoesNotLoadOrder(
            string invalidField)
        {
            var order = CreateSubmittedOrder();
            var valid = CreateCommand(order);

            var invalid = invalidField switch
            {
                "OrderId" => valid with { OrderId = Guid.Empty },
                "ExternalExecutionId" => valid with
                {
                    ExternalExecutionId = string.Empty
                },
                "Quantity" => valid with { Quantity = 0m },
                "Price" => valid with { Price = 0m },
                "ExecutedAt" => valid with { ExecutedAt = default },
                _ => throw new ArgumentOutOfRangeException(
                    nameof(invalidField))
            };

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => _handler.HandleAsync(invalid));

            Assert.Equal(0, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
            Assert.Empty(order.Executions);
        }

        [Fact]
        public async Task HandleAsync_Overfill_DoesNotSaveChanges()
        {
            var order = CreateSubmittedOrder();

            var command = CreateCommand(
                order,
                quantity: 101m);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => _handler.HandleAsync(command));

            Assert.Equal(OrderStatus.Submitted, order.Status);
            Assert.Empty(order.Executions);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_LimitPriceViolation_DoesNotSaveChanges()
        {
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Limit,
                100m,
                150m);

            order.MarkSubmitted();

            _repository.Seed(order);

            var command = CreateCommand(
                order,
                price: 151m);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _handler.HandleAsync(command));

            Assert.Empty(order.Executions);
            Assert.Equal(OrderStatus.Submitted, order.Status);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_OrderNotFound_ThrowsException()
        {
            var orderId = Guid.NewGuid();

            var command = new ProcessExecutionCommand(
                orderId,
                "EXEC-001",
                40m,
                150m,
                ExecutionTime);

            var exception =
                await Assert.ThrowsAsync<OrderNotFoundException>(
                    () => _handler.HandleAsync(command));

            Assert.Equal(orderId, exception.OrderId);
            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_NullCommand_ThrowsException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(
                () => _handler.HandleAsync(null!));

            Assert.Equal(0, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_CancelledToken_DoesNotModifyOrder()
        {
            var order = CreateSubmittedOrder();

            using var source = new CancellationTokenSource();
            source.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _handler.HandleAsync(
                    CreateCommand(order),
                    source.Token));

            Assert.Empty(order.Executions);
            Assert.Equal(OrderStatus.Submitted, order.Status);
            Assert.Equal(0, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_PropagatesCancellationToken()
        {
            var order = CreateSubmittedOrder();

            using var source = new CancellationTokenSource();

            await _handler.HandleAsync(
                CreateCommand(order),
                source.Token);

            Assert.Equal(
                source.Token,
                _repository.LastGetByIdCancellationToken);

            Assert.Equal(
                source.Token,
                _unitOfWork.LastCancellationToken);
        }

        [Fact]
        public async Task HandleAsync_RepositoryFailure_DoesNotSaveChanges()
        {
            var order = CreateSubmittedOrder();

            var expectedException =
                new InvalidOperationException("Repository failure.");

            _repository.GetByIdException = expectedException;

            var exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(CreateCommand(order)));

            Assert.Same(expectedException, exception);
            Assert.Empty(order.Executions);
            Assert.Equal(1, _repository.GetByIdCallCount);
            Assert.Equal(0, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task HandleAsync_SaveFailure_PropagatesException()
        {
            var order = CreateSubmittedOrder();

            var expectedException =
                new InvalidOperationException("Persistence failure.");

            _unitOfWork.SaveException = expectedException;

            var exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _handler.HandleAsync(CreateCommand(order)));

            Assert.Same(expectedException, exception);
            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);

            // The fake does not implement transactional rollback.
            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
        }

        [Fact]
        public async Task HandleAsync_ValidCommand_AppliesExecutionBeforeSaving()
        {
            var order = CreateSubmittedOrder();

            _unitOfWork.OnSaveChanges = () =>
            {
                Assert.Single(order.Executions);
                Assert.Equal(40m, order.FilledQuantity);
                Assert.Equal(
                    OrderStatus.PartiallyFilled,
                    order.Status);

                Assert.Equal(1, _repository.GetByIdCallCount);
            };

            await _handler.HandleAsync(CreateCommand(order));

            Assert.Equal(1, _unitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public void Constructor_NullRepository_ThrowsException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ProcessExecutionHandler(
                    null!,
                    _unitOfWork));
        }

        [Fact]
        public void Constructor_NullUnitOfWork_ThrowsException()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ProcessExecutionHandler(
                    _repository,
                    null!));
        }

        private Order CreateSubmittedOrder()
        {
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            _repository.Seed(order);

            return order;
        }

        private static ProcessExecutionCommand CreateCommand(
            Order order,
            string externalExecutionId = "EXEC-001",
            decimal quantity = 40m,
            decimal price = 150m)
        {
            return new ProcessExecutionCommand(
                order.Id,
                externalExecutionId,
                quantity,
                price,
                ExecutionTime);
        }
    }
}
