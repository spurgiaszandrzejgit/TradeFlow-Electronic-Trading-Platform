
using FluentValidation;

namespace TradeFlow.Application.Orders.Commands.SubmitOrder
{
    /// <summary>
    /// Validates internal order submission confirmations.
    /// </summary>
    public sealed class SubmitOrderCommandValidator
        : AbstractValidator<SubmitOrderCommand>
    {
        public SubmitOrderCommandValidator()
        {
            RuleFor(x => x.OrderId)
                .NotEmpty()
                .WithMessage("Order ID must not be empty.");
        }
    }
}
