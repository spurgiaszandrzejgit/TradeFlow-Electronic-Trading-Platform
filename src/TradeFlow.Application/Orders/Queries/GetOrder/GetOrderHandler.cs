
using MediatR;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Exceptions;
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Application.Orders.Mapping;

namespace TradeFlow.Application.Orders.Queries.GetOrder
{
    /// <summary>
    /// Retrieves an order and maps it to a read-only DTO.
    /// </summary>
    public sealed class GetOrderHandler
        : IRequestHandler<GetOrderQuery, OrderDto>
    {
        private readonly IOrderRepository _orderRepository;

        public GetOrderHandler(
            IOrderRepository orderRepository)
        {
            ArgumentNullException.ThrowIfNull(orderRepository);

            _orderRepository = orderRepository;
        }

        public async Task<OrderDto> Handle(
            GetOrderQuery query,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(query);

            cancellationToken.ThrowIfCancellationRequested();

            if (query.OrderId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Order ID must not be empty.",
                    nameof(query.OrderId));
            }

            var order = await _orderRepository.GetByIdAsync(
                query.OrderId,
                cancellationToken);

            if (order is null)
            {
                throw new OrderNotFoundException(query.OrderId);
            }

            cancellationToken.ThrowIfCancellationRequested();

            return OrderMapper.ToDto(order);
        }
    }
}
