
using MediatR;
using TradeFlow.Application.Orders.DTOs;

namespace TradeFlow.Application.Orders.Queries.GetOrder
{
    /// <summary>
    /// Requests the details of an existing order.
    /// </summary>
    public sealed record GetOrderQuery(Guid OrderId)
        : IRequest<OrderDto>;
}
