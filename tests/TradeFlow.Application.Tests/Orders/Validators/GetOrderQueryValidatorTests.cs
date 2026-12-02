using FluentValidation.TestHelper;
using TradeFlow.Application.Orders.Queries.GetOrder;

namespace TradeFlow.Application.Tests.Orders.Validators
{
    public sealed class GetOrderQueryValidatorTests
    {
        private readonly GetOrderQueryValidator _validator = new();

        [Fact]
        public void Validate_ValidOrderId_HasNoValidationErrors()
        {
            var query = new GetOrderQuery(Guid.NewGuid());

            var result = _validator.TestValidate(query);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_EmptyOrderId_HasValidationError()
        {
            var query = new GetOrderQuery(Guid.Empty);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.OrderId)
                .WithErrorMessage("Order ID must not be empty.")
                .Only();
        }
    }
}