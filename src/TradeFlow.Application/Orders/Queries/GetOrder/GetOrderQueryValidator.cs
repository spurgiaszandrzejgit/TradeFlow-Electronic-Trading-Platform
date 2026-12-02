using FluentValidation;

namespace TradeFlow.Application.Orders.Queries.GetOrder
{
    /// <summary>
    /// Validates requests to retrieve existing orders.
    /// </summary>
    public sealed class GetOrderQueryValidator
        : AbstractValidator<GetOrderQuery>
    {
        public GetOrderQueryValidator()
        {
            RuleFor(x => x.OrderId)
                .NotEmpty()
                .WithMessage("Order ID must not be empty.");
        }
    }
}