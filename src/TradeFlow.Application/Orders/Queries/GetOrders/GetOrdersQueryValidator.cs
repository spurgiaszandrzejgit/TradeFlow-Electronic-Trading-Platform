using FluentValidation;

namespace TradeFlow.Application.Orders.Queries.GetOrders
{
    /// <summary>
    /// Validates filtered and paginated order search requests.
    /// </summary>
    public sealed class GetOrdersQueryValidator
        : AbstractValidator<GetOrdersQuery>
    {
        private const int MaxPageSize = 100;

        public GetOrdersQueryValidator()
        {
            RuleFor(x => x.PageNumber)
                .Cascade(CascadeMode.Stop)
                .GreaterThan(0)
                .WithMessage(
                    "Page number must be greater than zero.")
                .Must((query, pageNumber) =>
                    ((long)pageNumber - 1) * query.PageSize
                        <= int.MaxValue)
                .WithMessage(
                    "The requested page offset is too large.")
                .When(
                    x => x.PageSize > 0 &&
                         x.PageSize <= MaxPageSize,
                    ApplyConditionTo.CurrentValidator);

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, MaxPageSize)
                .WithMessage(
                    $"Page size must be between 1 and {MaxPageSize}.");

            RuleFor(x => x.Status)
                .IsInEnum()
                .WithMessage("Order status is invalid.");

            RuleFor(x => x.Side)
                .IsInEnum()
                .WithMessage("Order side is invalid.");

            RuleFor(x => x.Type)
                .IsInEnum()
                .WithMessage("Order type is invalid.");

            RuleFor(x => x.SortDirection)
                .IsInEnum()
                .WithMessage("Sort direction is invalid.");
        }
    }
}
