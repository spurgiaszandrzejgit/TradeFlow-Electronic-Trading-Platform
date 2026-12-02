
using FluentValidation.TestHelper;
using TradeFlow.Application.Orders.Commands.CreateOrder;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Tests.Orders.Validators
{
    public sealed class CreateOrderCommandValidatorTests
    {
        private readonly CreateOrderCommandValidator _validator = new();

        private static CreateOrderCommand CreateValidCommand()
        {
            return new CreateOrderCommand(
                Symbol: "AAPL",
                Side: OrderSide.Buy,
                Type: OrderType.Limit,
                Quantity: 100m,
                LimitPrice: 150m);
        }

        [Fact]
        public void Validate_ValidLimitOrder_HasNoValidationErrors()
        {
            var command = CreateValidCommand();

            var result = _validator.TestValidate(command);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_ValidMarketOrder_HasNoValidationErrors()
        {
            var command = CreateValidCommand() with
            {
                Type = OrderType.Market,
                LimitPrice = null
            };

            var result = _validator.TestValidate(command);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_InvalidSymbol_HasValidationError(
            string? symbol)
        {
            var command = CreateValidCommand() with
            {
                Symbol = symbol!
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.Symbol)
                .WithErrorMessage("Symbol is required.")
                .Only();
        }

        [Fact]
        public void Validate_InvalidOrderSide_HasValidationError()
        {
            var command = CreateValidCommand() with
            {
                Side = (OrderSide)999
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.Side)
                .WithErrorMessage("Order side is invalid.")
                .Only();
        }

        [Fact]
        public void Validate_InvalidOrderType_HasValidationError()
        {
            var command = CreateValidCommand() with
            {
                Type = (OrderType)999
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.Type)
                .WithErrorMessage("Order type is invalid.")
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
                .WithErrorMessage("Quantity must be positive.")
                .Only();
        }

        [Fact]
        public void Validate_LimitOrderWithoutLimitPrice_HasValidationError()
        {
            var command = CreateValidCommand() with
            {
                LimitPrice = null
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.LimitPrice)
                .WithErrorMessage(
                    "Limit orders require a limit price.")
                .Only();

            Assert.Single(result.Errors);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_LimitOrderWithInvalidLimitPrice_HasValidationError(
            decimal limitPrice)
        {
            var command = CreateValidCommand() with
            {
                LimitPrice = limitPrice
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.LimitPrice)
                .WithErrorMessage("Limit price must be positive.")
                .Only();
        }

        [Theory]
        [InlineData(150)]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_MarketOrderWithLimitPrice_HasValidationError(
            decimal limitPrice)
        {
            var command = CreateValidCommand() with
            {
                Type = OrderType.Market,
                LimitPrice = limitPrice
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.LimitPrice)
                .WithErrorMessage(
                    "Market orders must not have a limit price.")
                .Only();
        }

        [Fact]
        public void Validate_MultipleInvalidProperties_HasMultipleValidationErrors()
        {
            var command = CreateValidCommand() with
            {
                Symbol = "",
                Side = (OrderSide)999,
                Quantity = 0m,
                LimitPrice = null
            };

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.Symbol);
            result.ShouldHaveValidationErrorFor(x => x.Side);
            result.ShouldHaveValidationErrorFor(x => x.Quantity);
            result.ShouldHaveValidationErrorFor(x => x.LimitPrice);

            Assert.Equal(4, result.Errors.Count);
        }

        [Fact]
        public void Validate_SymbolRequiringNormalization_HasNoValidationErrors()
        {
            var command = CreateValidCommand() with
            {
                Symbol = " aapl "
            };

            var result = _validator.TestValidate(command);

            result.ShouldNotHaveAnyValidationErrors();

            Assert.Equal(" aapl ", command.Symbol);
        }
    }
}
