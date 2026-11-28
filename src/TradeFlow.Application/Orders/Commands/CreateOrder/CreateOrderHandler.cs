using System;
using System.Collections.Generic;
using System.Text;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Application.Orders.Commands.CreateOrder
{
    // Handles the creation and persistence of a new trading order.
    public sealed class CreateOrderHandler
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CreateOrderHandler(IOrderRepository orderRepository, IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(orderRepository);
            ArgumentNullException.ThrowIfNull(unitOfWork);

            _orderRepository = orderRepository;
            _unitOfWork = unitOfWork;
        }

        // Creates a new order and returns its identifier
        public async Task<Guid> HandleAsync(
            CreateOrderCommand command,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(command);

            cancellationToken.ThrowIfCancellationRequested();

            var order = Order.Create(
                command.Symbol,
                command.Side,
                command.Type,
                command.Quantity,
                command.LimitPrice);

            await _orderRepository.AddAsync(
                order,
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            return order.Id;
        }
    }
}
