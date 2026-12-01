using MediatR;

namespace TradeFlow.Application.Orders.Commands.CancelOrder
{
    public sealed record CancelOrderCommand(
        Guid OrderId) : IRequest;
}