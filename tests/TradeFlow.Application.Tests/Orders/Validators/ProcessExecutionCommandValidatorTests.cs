
using FluentValidation.TestHelper;
using TradeFlow.Application.Orders.Commands.ProcessExecution;

namespace TradeFlow.Application.Tests.Orders.Validators
{
    public sealed class ProcessExecutionCommandValidatorTests
    {
        private readonly ProcessExecutionCommandValidator _validator = new();

        private static readonly DateTimeOffset BaseTime =
            new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        private static ProcessExecutionCommand CreateValidCommand()
        {
            return new ProcessExecutionCommand(
                OrderId: Guid.NewGuid(),
                ExternalExecutionId: "EXEC-001",
                Quantity: 40m,
                Price: 150m,
                ExecutedAt: BaseTime);
        }

        [Fact]
        public void Validate_ValidExecution_HasNoValidationErrors()
        {
            var command = CreateValidCommand();

            var result = _validator.TestValidate(command);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_EmptyOrderId_HasValidationError()
        {
            var command = CreateValidCommand() with
            {
                OrderId = Guid.Empty
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.OrderId)
                .WithErrorMessage("Order identifier is required.")
                .Only();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_InvalidExternalExecutionId_HasValidationError(
            string? externalExecutionId)
        {
            var command = CreateValidCommand() with
            {
                ExternalExecutionId = externalExecutionId!
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(
                    x => x.ExternalExecutionId)
                .WithErrorMessage(
                    "External execution identifier is required.")
                .Only();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_InvalidQuantity_HasValidationError(
            decimal quantity)
        {
            var command = CreateValidCommand() with
            {
                Quantity = quantity
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.Quantity)
                .WithErrorMessage(
                    "Execution quantity must be positive.")
                .Only();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_InvalidPrice_HasValidationError(
            decimal price)
        {
            var command = CreateValidCommand() with
            {
                Price = price
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.Price)
                .WithErrorMessage(
                    "Execution price must be positive.")
                .Only();
        }

        [Fact]
        public void Validate_DefaultExecutedAt_HasValidationError()
        {
            var command = CreateValidCommand() with
            {
                ExecutedAt = default
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.ExecutedAt)
                .WithErrorMessage(
                    "Execution timestamp is required.")
                .Only();
        }

        [Fact]
        public void Validate_MultipleInvalidProperties_HasMultipleValidationErrors()
        {
            var command = CreateValidCommand() with
            {
                OrderId = Guid.Empty,
                ExternalExecutionId = "",
                Quantity = 0m,
                Price = 0m,
                ExecutedAt = default
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.OrderId);
            result.ShouldHaveValidationErrorFor(x => x.ExternalExecutionId);
            result.ShouldHaveValidationErrorFor(x => x.Quantity);
            result.ShouldHaveValidationErrorFor(x => x.Price);
            result.ShouldHaveValidationErrorFor(x => x.ExecutedAt);

            Assert.Equal(5, result.Errors.Count);
        }

        [Fact]
        public void Validate_FractionalQuantityAndPrice_HasNoValidationErrors()
        {
            var command = CreateValidCommand() with
            {
                Quantity = 0.125m,
                Price = 150.1234m
            };

            var result = _validator.TestValidate(command);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_TimestampWithNonZeroOffset_HasNoValidationErrors()
        {
            var command = CreateValidCommand() with
            {
                ExecutedAt = BaseTime.ToOffset(
                    TimeSpan.FromHours(2))
            };

            var result = _validator.TestValidate(command);

            result.ShouldNotHaveAnyValidationErrors();
        }
    }
}
