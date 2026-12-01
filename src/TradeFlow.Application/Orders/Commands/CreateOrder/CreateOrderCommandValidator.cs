
using FluentValidation;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Orders.Commands.CreateOrder
{
    /// <summary>
    /// Validates requests to create new trading orders.
    /// </summary>
    public sealed class CreateOrderCommandValidator
        : AbstractValidator<CreateOrderCommand>
    {
        public CreateOrderCommandValidator()
        {
            RuleFor(x => x.Symbol)
                .NotEmpty()
                .WithMessage("Symbol is required.");

            RuleFor(x => x.Side)
                .IsInEnum()
                .WithMessage("Order side is invalid.");

            RuleFor(x => x.Type)
                .IsInEnum()
                .WithMessage("Order type is invalid.");

            RuleFor(x => x.Quantity)
                .GreaterThan(0m)
                .WithMessage("Quantity must be positive.");

            When(x => x.Type == OrderType.Limit, () =>
            {
                RuleFor(x => x.LimitPrice)
                    .Cascade(CascadeMode.Stop)
                    .NotNull()
                    .WithMessage(
                        "Limit orders require a limit price.")
                    .GreaterThan(0m)
                    .WithMessage(
                        "Limit price must be positive.");
            });

            When(x => x.Type == OrderType.Market, () =>
            {
                RuleFor(x => x.LimitPrice)
                    .Null()
                    .WithMessage(
                        "Market orders must not have a limit price.");
            });
        }
    }
}
