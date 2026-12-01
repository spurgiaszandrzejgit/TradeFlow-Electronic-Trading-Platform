using MediatR;

namespace TradeFlow.Application.Orders.Commands.SubmitOrder
{
    // Represents an internal confirmation that an order
    // has been dispatched to the trading system.
    public sealed record SubmitOrderCommand(
        Guid OrderId) : IRequest;
}