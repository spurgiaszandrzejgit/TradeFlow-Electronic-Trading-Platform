
using FluentValidation;

namespace TradeFlow.Application.Orders.Commands.ProcessExecution
{
    /// <summary>
    /// Validates executions received from external trading systems.
    /// </summary>
    public sealed class ProcessExecutionCommandValidator
        : AbstractValidator<ProcessExecutionCommand>
    {
        public ProcessExecutionCommandValidator()
        {
            RuleFor(x => x.OrderId)
                .NotEmpty()
                .WithMessage("Order identifier is required.");

            RuleFor(x => x.ExternalExecutionId)
                .NotEmpty()
                .WithMessage(
                    "External execution identifier is required.");

            RuleFor(x => x.Quantity)
                .GreaterThan(0m)
                .WithMessage(
                    "Execution quantity must be positive.");

            RuleFor(x => x.Price)
                .GreaterThan(0m)
                .WithMessage(
                    "Execution price must be positive.");

            RuleFor(x => x.ExecutedAt)
                .NotEmpty()
                .WithMessage(
                    "Execution timestamp is required.");
        }
    }
}
