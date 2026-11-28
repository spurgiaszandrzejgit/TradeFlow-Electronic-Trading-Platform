using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Tests
{
    public class OrderTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void Create_InvalidQuantity_ThrowsException(decimal quantity)
        {
            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Order.Create(
                    "AAPL",
                    OrderSide.Buy,
                    OrderType.Market,
                    quantity));
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        public void Create_InvalidSymbol_ThrowsException(string? symbol)
        {
            Assert.Throws<ArgumentException>(() =>
                Order.Create(
                    symbol!,
                    OrderSide.Buy,
                    OrderType.Market,
                    10m));
        }

        public static TheoryData<decimal?> InvalidLimitPrices => new()
        {
            null,
            0m,
            -100m
        };

        [Theory]
        [MemberData(nameof(InvalidLimitPrices))]
        public void Create_LimitOrderWithInvalidPrice_ThrowsException(
            decimal? limitPrice)
        {
            Assert.Throws<ArgumentException>(() =>
                Order.Create(
                    "AAPL",
                    OrderSide.Buy,
                    OrderType.Limit,
                    10m,
                    limitPrice));
        }

        [Fact]
        public void Create_MarketOrderWithLimitPrice_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                Order.Create(
                    "AAPL",
                    OrderSide.Buy,
                    OrderType.Market,
                    10m,
                    250m));
        }

        //Market Order
        [Fact]
        public void Create_ValidMarketOrder_ReturnsPendingOrder()
        {
            // Arrange
            const string symbol = "AAPL";
            const decimal quantity = 10m;

            // Act
            var order = Order.Create(
                symbol,
                OrderSide.Buy,
                OrderType.Market,
                quantity);

            // Assert
            Assert.NotNull(order);
            Assert.NotEqual(Guid.Empty, order.Id);
            Assert.Equal("AAPL", order.Symbol);
            Assert.Equal(OrderSide.Buy, order.Side);
            Assert.Equal(OrderType.Market, order.Type);
            Assert.Equal(10m, order.Quantity);
            Assert.Null(order.LimitPrice);
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.True(order.CreatedAt <= DateTimeOffset.UtcNow);
        }

        //Limit Order
        [Fact]
        public void Create_ValidLimitOrder_ReturnsPendingOrder()
        {
            // Arrange
            const decimal limitPrice = 250m;

            // Act
            var order = Order.Create(
                "MSFT",
                OrderSide.Sell,
                OrderType.Limit,
                5m,
                limitPrice);

            // Assert
            Assert.NotEqual(Guid.Empty, order.Id);
            Assert.Equal("MSFT", order.Symbol);
            Assert.Equal(OrderSide.Sell, order.Side);
            Assert.Equal(OrderType.Limit, order.Type);
            Assert.Equal(5m, order.Quantity);
            Assert.Equal(limitPrice, order.LimitPrice);
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(0m, order.FilledQuantity);
        }

        [Theory]
        [InlineData("aapl", "AAPL")]
        [InlineData(" AAPL ", "AAPL")]
        [InlineData("msft", "MSFT")]
        public void Create_ValidSymbol_NormalizesSymbol(string input, string expected)
        {
            // Act
            var order = Order.Create(
                input,
                OrderSide.Buy,
                OrderType.Market,
                10m);

            // Assert
            Assert.Equal(expected, order.Symbol);
        }


        [Fact]
        public void Create_InvalidOrderSide_ThrowsException()
        {
            // Arrange
            var invalidSide = (OrderSide)999;

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
                Order.Create(
                    "AAPL",
                    invalidSide,
                    OrderType.Market,
                    10m));

            // Assert
            Assert.Equal("side", exception.ParamName);
        }

        [Fact]
        public void Create_InvalidOrderType_ThrowsException()
        {
            // Arrange
            var invalidType = (OrderType)999;

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
                Order.Create(
                    "AAPL",
                    OrderSide.Buy,
                    invalidType,
                    10m));

            // Assert
            Assert.Equal("type", exception.ParamName);
        }

        [Fact]
        public void MarkSubmitted_PendingOrder_ChangesStatusToSubmitted()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                10m);

            // Act
            order.MarkSubmitted();

            // Assert
            Assert.Equal(OrderStatus.Submitted, order.Status);
        }

        [Fact]
        public void MarkSubmitted_AlreadySubmittedOrder_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                10m);

            order.MarkSubmitted();

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.MarkSubmitted());

            // Assert
            Assert.Equal(OrderStatus.Submitted, order.Status);
        }

        private static Execution CreateExecution(
            Order order,
            decimal quantity,
            decimal price = 150m,
            string? externalExecutionId = null)
        {
            return Execution.Create(
                order.Id,
                externalExecutionId ?? Guid.NewGuid().ToString("N"),
                quantity,
                price,
                DateTimeOffset.UtcNow);
        }

        [Fact]
        public void ApplyExecution_PartialQuantity_ChangesStatusToPartiallyFilled()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            // Act
            order.ApplyExecution(CreateExecution(order, 40m));

            // Assert
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(60m, order.RemainingQuantity);
            Assert.Equal(OrderStatus.PartiallyFilled, order.Status);
        }

        [Fact]
        public void ApplyExecution_FullQuantity_ChangesStatusToFilled()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            // Act
            order.ApplyExecution(CreateExecution(order, 100m));

            // Assert
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Equal(0m, order.RemainingQuantity);
            Assert.Equal(OrderStatus.Filled, order.Status);
        }

        [Fact]
        public void ApplyExecution_MultipleExecutions_ChangesStatusToFilled()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            // Act
            order.ApplyExecution(CreateExecution(order, 40m));
            order.ApplyExecution(CreateExecution(order, 30m));
            order.ApplyExecution(CreateExecution(order, 30m));

            // Assert
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Equal(0m, order.RemainingQuantity);
            Assert.Equal(OrderStatus.Filled, order.Status);
        }

        [Fact]
        public void ApplyExecution_ExceedsRemainingQuantity_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();
            order.ApplyExecution(CreateExecution(order, 80m));

            // Act
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                order.ApplyExecution(CreateExecution(order, 30m)));

            // Assert
            Assert.Equal(80m, order.FilledQuantity);
            Assert.Equal(20m, order.RemainingQuantity);
            Assert.Equal(OrderStatus.PartiallyFilled, order.Status);
            Assert.Single(order.Executions);
        }

        [Fact]
        public void ApplyExecution_PendingOrder_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.ApplyExecution(CreateExecution(order, 40m)));

            // Assert
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(OrderStatus.Pending, order.Status);
        }

        [Fact]
        public void ApplyExecution_AlreadyFilledOrder_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();
            order.ApplyExecution(CreateExecution(order, 100m));

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.ApplyExecution(CreateExecution(order, 10m)));

            // Assert
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Equal(0m, order.RemainingQuantity);
            Assert.Equal(OrderStatus.Filled, order.Status);
        }

        [Fact]
        public void Cancel_PendingOrder_ChangesStatusToCancelled()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            // Act
            order.Cancel();

            // Assert
            Assert.Equal(OrderStatus.Cancelled, order.Status);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(100m, order.RemainingQuantity);
        }

        [Fact]
        public void Cancel_SubmittedOrder_ChangesStatusToCancelled()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            // Act
            order.Cancel();

            // Assert
            Assert.Equal(OrderStatus.Cancelled, order.Status);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(100m, order.RemainingQuantity);
        }

        [Fact]
        public void Cancel_PartiallyFilledOrder_PreservesExecutedQuantity()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();
            order.ApplyExecution(CreateExecution(order, 40m));

            // Act
            order.Cancel();

            // Assert
            Assert.Equal(OrderStatus.Cancelled, order.Status);
            Assert.Equal(100m, order.Quantity);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(60m, order.RemainingQuantity);
        }

        [Fact]
        public void Cancel_FilledOrder_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();
            order.ApplyExecution(CreateExecution(order, 100m));

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.Cancel());

            // Assert
            Assert.Equal(OrderStatus.Filled, order.Status);
            Assert.Equal(100m, order.FilledQuantity);
        }

        [Fact]
        public void Cancel_AlreadyCancelledOrder_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.Cancel();

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.Cancel());

            // Assert
            Assert.Equal(OrderStatus.Cancelled, order.Status);
        }

        [Fact]
        public void Reject_PendingOrder_ChangesStatusToRejected()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            // Act
            order.Reject();

            // Assert
            Assert.Equal(OrderStatus.Rejected, order.Status);
            Assert.Equal(0m, order.FilledQuantity);
        }

        [Fact]
        public void Reject_SubmittedOrder_ChangesStatusToRejected()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            // Act
            order.Reject();

            // Assert
            Assert.Equal(OrderStatus.Rejected, order.Status);
            Assert.Equal(0m, order.FilledQuantity);
        }

        [Fact]
        public void Reject_PartiallyFilledOrder_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();
            order.ApplyExecution(CreateExecution(order, 40m));

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.Reject());

            // Assert
            Assert.Equal(OrderStatus.PartiallyFilled, order.Status);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(60m, order.RemainingQuantity);
        }

        [Theory]
        [InlineData(OrderStatus.Filled)]
        [InlineData(OrderStatus.Cancelled)]
        [InlineData(OrderStatus.Rejected)]
        public void TerminalOrder_StateCannotBeChanged( OrderStatus terminalStatus)
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            switch (terminalStatus)
            {
                case OrderStatus.Filled:
                    order.MarkSubmitted();
                    order.ApplyExecution(CreateExecution(order, 100m));
                    break;

                case OrderStatus.Cancelled:
                    order.Cancel();
                    break;

                case OrderStatus.Rejected:
                    order.Reject();
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(terminalStatus));
            }

            var filledQuantity = order.FilledQuantity;
            var remainingQuantity = order.RemainingQuantity;

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() =>
                order.MarkSubmitted());

            Assert.Throws<InvalidOperationException>(() =>
                order.ApplyExecution(CreateExecution(order, 10m)));

            Assert.Throws<InvalidOperationException>(() =>
                order.Cancel());

            Assert.Throws<InvalidOperationException>(() =>
                order.Reject());

            Assert.Equal(terminalStatus, order.Status);
            Assert.Equal(filledQuantity, order.FilledQuantity);
            Assert.Equal(remainingQuantity, order.RemainingQuantity);
        }

        [Fact]
        public void Create_NewOrder_HasNoExecutions()
        {
            // Arrange & Act
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            // Assert
            Assert.Empty(order.Executions);
            Assert.Equal(0m, order.TotalExecutedValue);
            Assert.Null(order.AverageExecutionPrice);
        }

        [Fact]
        public void ApplyExecution_ValidExecution_AddsToCollection()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            var execution = CreateExecution(order, 40m);

            // Act
            order.ApplyExecution(execution);

            // Assert
            Assert.Single(order.Executions);
            Assert.Contains(execution, order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
        }

        [Fact]
        public void ApplyExecution_MultipleExecutions_CalculatesAveragePrice()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            // Act
            order.ApplyExecution(CreateExecution(order, 40m, 150m));
            order.ApplyExecution(CreateExecution(order, 30m, 151m));
            order.ApplyExecution(CreateExecution(order, 30m, 152m));

            // Assert
            Assert.Equal(3, order.Executions.Count);
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Equal(15090m, order.TotalExecutedValue);
            Assert.Equal(150.90m, order.AverageExecutionPrice);
            Assert.Equal(OrderStatus.Filled, order.Status);
        }

        [Fact]
        public void ApplyExecution_DifferentOrderId_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            var anotherOrder = Order.Create(
                "MSFT",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            var execution = CreateExecution(anotherOrder, 40m);

            // Act
            Assert.Throws<ArgumentException>(() =>
                order.ApplyExecution(execution));

            // Assert
            Assert.Empty(order.Executions);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(OrderStatus.Submitted, order.Status);
        }

        [Fact]
        public void ApplyExecution_DuplicateExecution_DoesNotChangeState()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            var executedAt = DateTimeOffset.UtcNow;

            var first = Execution.Create(
                order.Id, "EXEC-001", 40m, 150m, executedAt);

            var duplicate = Execution.Create(
                order.Id, "EXEC-001", 40m, 150m, executedAt);

            // Act
            order.ApplyExecution(first);
            order.ApplyExecution(duplicate);

            // Assert
            Assert.NotEqual(first.Id, duplicate.Id);
            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
            Assert.Equal(OrderStatus.PartiallyFilled, order.Status);
        }

        [Fact]
        public void ApplyExecution_DuplicateAfterFullFill_DoesNotChangeState()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            var execution = CreateExecution(order, 100m);

            // Act
            order.ApplyExecution(execution);
            order.ApplyExecution(execution);

            // Assert
            Assert.Single(order.Executions);
            Assert.Equal(100m, order.FilledQuantity);
            Assert.Equal(OrderStatus.Filled, order.Status);
        }

        [Fact]
        public void ApplyExecution_ConflictingDuplicate_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            var executedAt = DateTimeOffset.UtcNow;

            var first = Execution.Create(
                order.Id, "EXEC-001", 40m, 150m, executedAt);

            var conflicting = Execution.Create(
                order.Id, "EXEC-001", 50m, 150m, executedAt);

            order.ApplyExecution(first);

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.ApplyExecution(conflicting));

            // Assert
            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
        }

        [Fact]
        public void ApplyExecution_NullExecution_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            // Act
            Assert.Throws<ArgumentNullException>(() =>
                order.ApplyExecution(null!));

            // Assert
            Assert.Empty(order.Executions);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(OrderStatus.Submitted, order.Status);
        }

        [Fact]
        public void Cancel_PartiallyFilledOrder_PreservesExecutions()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();
            order.ApplyExecution(CreateExecution(order, 40m, 150m));

            // Act
            order.Cancel();

            // Assert
            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
            Assert.Equal(150m, order.AverageExecutionPrice);
            Assert.Equal(OrderStatus.Cancelled, order.Status);
        }

        [Theory]
        [InlineData(OrderSide.Buy, 145)]
        [InlineData(OrderSide.Buy, 150)]
        [InlineData(OrderSide.Sell, 150)]
        [InlineData(OrderSide.Sell, 155)]
        public void ApplyExecution_ValidLimitPrice_AcceptsExecution(
            OrderSide side,
            decimal executionPrice)
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                side,
                OrderType.Limit,
                100m,
                150m);

            order.MarkSubmitted();

            var execution = CreateExecution(
                order, 40m, executionPrice);

            // Act
            order.ApplyExecution(execution);

            // Assert
            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(executionPrice, order.AverageExecutionPrice);
            Assert.Equal(OrderStatus.PartiallyFilled, order.Status);
        }

        [Theory]
        [InlineData(OrderSide.Buy, 155)]
        [InlineData(OrderSide.Sell, 145)]
        public void ApplyExecution_InvalidLimitPrice_ThrowsException(
            OrderSide side,
            decimal executionPrice)
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                side,
                OrderType.Limit,
                100m,
                150m);

            order.MarkSubmitted();

            var execution = CreateExecution(
                order, 40m, executionPrice);

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.ApplyExecution(execution));

            // Assert
            Assert.Empty(order.Executions);
            Assert.Equal(0m, order.FilledQuantity);
            Assert.Equal(100m, order.RemainingQuantity);
            Assert.Equal(0m, order.TotalExecutedValue);
            Assert.Null(order.AverageExecutionPrice);
            Assert.Equal(OrderStatus.Submitted, order.Status);
        }

        [Theory]
        [InlineData(OrderSide.Buy, 100)]
        [InlineData(OrderSide.Buy, 200)]
        [InlineData(OrderSide.Sell, 100)]
        [InlineData(OrderSide.Sell, 200)]
        public void ApplyExecution_MarketOrder_AcceptsValidPrice(
            OrderSide side,
            decimal executionPrice)
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                side,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            // Act
            order.ApplyExecution(
                CreateExecution(order, 100m, executionPrice));

            // Assert
            Assert.Equal(OrderStatus.Filled, order.Status);
            Assert.Equal(executionPrice, order.AverageExecutionPrice);
            Assert.Equal(100m, order.FilledQuantity);
        }

        [Fact]
        public void ActiveQuantity_OrderLifecycle_ReturnsExpectedQuantity()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            Assert.Equal(100m, order.ActiveQuantity);
            Assert.False(order.IsTerminal);

            // Submit
            order.MarkSubmitted();

            Assert.Equal(100m, order.ActiveQuantity);
            Assert.False(order.IsTerminal);

            // Partial execution
            order.ApplyExecution(CreateExecution(order, 40m));

            Assert.Equal(60m, order.ActiveQuantity);
            Assert.False(order.IsTerminal);

            // Cancel
            order.Cancel();

            Assert.Equal(0m, order.ActiveQuantity);
            Assert.Equal(60m, order.RemainingQuantity);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.True(order.IsTerminal);
        }

        [Theory]
        [InlineData(OrderStatus.Filled)]
        [InlineData(OrderStatus.Cancelled)]
        [InlineData(OrderStatus.Rejected)]
        public void TerminalOrder_HasNoActiveQuantity(
            OrderStatus terminalStatus)
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            // Act
            switch (terminalStatus)
            {
                case OrderStatus.Filled:
                    order.MarkSubmitted();
                    order.ApplyExecution(
                        CreateExecution(order, 100m));
                    break;

                case OrderStatus.Cancelled:
                    order.Cancel();
                    break;

                case OrderStatus.Rejected:
                    order.Reject();
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(terminalStatus));
            }

            // Assert
            Assert.True(order.IsTerminal);
            Assert.Equal(0m, order.ActiveQuantity);
            Assert.Equal(terminalStatus, order.Status);
        }

        [Fact]
        public void Executions_ExternalModification_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            order.ApplyExecution(
                CreateExecution(order, 40m));

            var anotherExecution = CreateExecution(order, 30m);

            var collection =
                Assert.IsAssignableFrom<ICollection<Execution>>(
                    order.Executions);

            // Act & Assert
            Assert.True(collection.IsReadOnly);

            Assert.Throws<NotSupportedException>(() =>
                collection.Add(anotherExecution));

            Assert.Throws<NotSupportedException>(() =>
                collection.Clear());

            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
        }

        [Fact]
        public void ApplyExecution_DuplicateAfterCancellation_DoesNotChangeState()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            var executedAt = DateTimeOffset.UtcNow;

            var execution = Execution.Create(
                order.Id,
                "EXEC-001",
                40m,
                150m,
                executedAt);

            order.ApplyExecution(execution);
            order.Cancel();

            var duplicate = Execution.Create(
                order.Id,
                "EXEC-001",
                40m,
                150m,
                executedAt);

            // Act
            order.ApplyExecution(duplicate);

            // Assert
            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
            Assert.Equal(0m, order.ActiveQuantity);
            Assert.Equal(OrderStatus.Cancelled, order.Status);
        }

        [Fact]
        public void ApplyExecution_DuplicateWithDifferentPrice_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            var executedAt = DateTimeOffset.UtcNow;

            var execution = Execution.Create(
                order.Id, "EXEC-001", 40m, 150m, executedAt);

            var conflicting = Execution.Create(
                order.Id, "EXEC-001", 40m, 155m, executedAt);

            order.ApplyExecution(execution);

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.ApplyExecution(conflicting));

            // Assert
            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
            Assert.Equal(150m, order.AverageExecutionPrice);
        }

        [Fact]
        public void ApplyExecution_DuplicateWithDifferentTimestamp_ThrowsException()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                100m);

            order.MarkSubmitted();

            var executedAt = DateTimeOffset.UtcNow;

            var execution = Execution.Create(
                order.Id, "EXEC-001", 40m, 150m, executedAt);

            var conflicting = Execution.Create(
                order.Id,
                "EXEC-001",
                40m,
                150m,
                executedAt.AddSeconds(1));

            order.ApplyExecution(execution);

            // Act
            Assert.Throws<InvalidOperationException>(() =>
                order.ApplyExecution(conflicting));

            // Assert
            Assert.Single(order.Executions);
            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(6000m, order.TotalExecutedValue);
        }

        [Fact]
        public void ApplyExecution_FractionalValues_CalculatesCorrectTotals()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                1m);

            order.MarkSubmitted();

            // Act
            order.ApplyExecution(
                CreateExecution(order, 0.25m, 100.10m));

            order.ApplyExecution(
                CreateExecution(order, 0.75m, 100.30m));

            // Assert
            Assert.Equal(1m, order.FilledQuantity);
            Assert.Equal(0m, order.RemainingQuantity);
            Assert.Equal(100.25m, order.TotalExecutedValue);
            Assert.Equal(100.25m, order.AverageExecutionPrice);
            Assert.Equal(OrderStatus.Filled, order.Status);
        }

        [Fact]
        public void AverageExecutionPrice_DoesNotRoundPrematurely()
        {
            // Arrange
            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Market,
                3m);

            order.MarkSubmitted();

            // Act
            order.ApplyExecution(CreateExecution(order, 1m, 100m));
            order.ApplyExecution(CreateExecution(order, 1m, 100m));
            order.ApplyExecution(CreateExecution(order, 1m, 100.01m));

            // Assert
            Assert.Equal(300.01m, order.TotalExecutedValue);
            Assert.Equal(300.01m / 3m, order.AverageExecutionPrice);
            Assert.NotEqual(100m, order.AverageExecutionPrice);
        }
    }
}
