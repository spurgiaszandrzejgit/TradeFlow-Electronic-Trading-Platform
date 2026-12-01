
using FluentValidation;

namespace TradeFlow.Application.Orders.Commands.CancelOrder
{
    /// <summary>
    /// Validates requests to cancel existing orders.
    /// </summary>
    public sealed class CancelOrderCommandValidator
        : AbstractValidator<CancelOrderCommand>
    {
        public CancelOrderCommandValidator()
        {
            RuleFor(x => x.OrderId)
                .NotEmpty()
                .WithMessage("Order ID must not be empty.");
        }
    }
}
