using FluentValidation.TestHelper;
using TradeFlow.Application.Orders.Commands.SubmitOrder;

namespace TradeFlow.Application.Tests.Orders.Validators
{
    public sealed class SubmitOrderCommandValidatorTests
    {
        private readonly SubmitOrderCommandValidator _validator = new();

        [Fact]
        public void Validate_ValidOrderId_HasNoValidationErrors()
        {
            var command = new SubmitOrderCommand(Guid.NewGuid());

            var result = _validator.TestValidate(command);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_EmptyOrderId_HasValidationError()
        {
            var command = new SubmitOrderCommand(Guid.Empty);

            var result = _validator.TestValidate(command);

            result.ShouldHaveValidationErrorFor(x => x.OrderId)
                .WithErrorMessage("Order ID must not be empty.")
                .Only();
        }
    }
}