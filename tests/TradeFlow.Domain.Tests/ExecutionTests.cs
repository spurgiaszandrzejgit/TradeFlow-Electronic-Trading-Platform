using System;
using System.Collections.Generic;
using System.Text;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Domain.Tests
{
    public class ExecutionTests
    {
        [Fact]
        public void Create_ValidExecution_ReturnsExecution()
        {
            // Arrange
            var orderId = Guid.NewGuid();
            const string externalExecutionId = "EXEC-001";
            const decimal quantity = 40m;
            const decimal price = 150m;
            var executedAt = DateTimeOffset.UtcNow;

            // Act
            var execution = Execution.Create(
                orderId,
                externalExecutionId,
                quantity,
                price,
                executedAt);

            // Assert
            Assert.NotEqual(Guid.Empty, execution.Id);
            Assert.Equal(orderId, execution.OrderId);
            Assert.Equal(externalExecutionId,
                execution.ExternalExecutionId);
            Assert.Equal(quantity, execution.Quantity);
            Assert.Equal(price, execution.Price);
            Assert.Equal(executedAt, execution.ExecutedAt);
            Assert.Equal(6000m, execution.NotionalValue);
        }

        [Fact]
        public void Create_EmptyOrderId_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                Execution.Create(
                    Guid.Empty,
                    "EXEC-001",
                    40m,
                    150m,
                    DateTimeOffset.UtcNow));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void Create_InvalidExternalExecutionId_ThrowsException(
            string? externalExecutionId)
        {
            Assert.Throws<ArgumentException>(() =>
                Execution.Create(
                    Guid.NewGuid(),
                    externalExecutionId!,
                    40m,
                    150m,
                    DateTimeOffset.UtcNow));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void Create_InvalidQuantity_ThrowsException(
            decimal quantity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Execution.Create(
                    Guid.NewGuid(),
                    "EXEC-001",
                    quantity,
                    150m,
                    DateTimeOffset.UtcNow));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void Create_InvalidPrice_ThrowsException(
            decimal price)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Execution.Create(
                    Guid.NewGuid(),
                    "EXEC-001",
                    40m,
                    price,
                    DateTimeOffset.UtcNow));
        }

        [Fact]
        public void Create_DefaultTimestamp_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                Execution.Create(
                    Guid.NewGuid(),
                    "EXEC-001",
                    40m,
                    150m,
                    default));
        }

        [Fact]
        public void Create_NonUtcTimestamp_NormalizesToUtc()
        {
            // Arrange
            var executedAt = new DateTimeOffset(
                2026, 11, 28, 10, 0, 0,
                TimeSpan.FromHours(1));

            // Act
            var execution = Execution.Create(
                Guid.NewGuid(),
                "EXEC-001",
                40m,
                150m,
                executedAt);

            // Assert
            Assert.Equal(TimeSpan.Zero,
                execution.ExecutedAt.Offset);

            Assert.Equal(executedAt.ToUniversalTime(),
                execution.ExecutedAt);
        }
    }
}

