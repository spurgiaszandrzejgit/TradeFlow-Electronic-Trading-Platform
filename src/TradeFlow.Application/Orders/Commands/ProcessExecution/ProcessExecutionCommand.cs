using MediatR;

namespace TradeFlow.Application.Orders.Commands.ProcessExecution
{
    /// <summary>
    /// Represents an execution received from an external
    /// trading system.
    /// </summary>
    public sealed record ProcessExecutionCommand(
        Guid OrderId,
        string ExternalExecutionId,
        decimal Quantity,
        decimal Price,
        DateTimeOffset ExecutedAt) : IRequest;
}