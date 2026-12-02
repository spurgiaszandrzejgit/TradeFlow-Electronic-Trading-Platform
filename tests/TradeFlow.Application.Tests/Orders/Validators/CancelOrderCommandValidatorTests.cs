using FluentValidation.TestHelper;
using TradeFlow.Application.Orders.Commands.CancelOrder;

namespace TradeFlow.Application.Tests.Orders.Validators
{
    public sealed class CancelOrderCommandValidatorTests
    {
        private readonly CancelOrderCommandValidator _validator = new();

        [Fact]
        public void Validate_ValidOrderId_HasNoValidationErrors()
        {
            var command = new CancelOrderCommand(Guid.NewGuid());

            var result = _validator.TestValidate(command);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_EmptyOrderId_HasValidationError()
        {
            var command = new CancelOrderCommand(Guid.Empty);

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.OrderId)
                .WithErrorMessage("Order ID must not be empty.")
                .Only();
        }
    }
}