using MediatR;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Exceptions;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Orders.Commands.CancelOrder
{
    /// <summary>
    /// Handles the local cancellation of an order
    /// that has not been submitted to the trading system.
    /// </summary>
    public sealed class CancelOrderHandler
        : IRequestHandler<CancelOrderCommand>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CancelOrderHandler(
            IOrderRepository orderRepository,
            IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(orderRepository);
            ArgumentNullException.ThrowIfNull(unitOfWork);

            _orderRepository = orderRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(
            CancelOrderCommand command,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(command);

            cancellationToken.ThrowIfCancellationRequested();

            if (command.OrderId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Order ID must not be empty.",
                    nameof(command.OrderId));
            }

            var order = await _orderRepository.GetByIdAsync(
                command.OrderId,
                cancellationToken);

            if (order is null)
            {
                throw new OrderNotFoundException(command.OrderId);
            }

            // Only local, unsubmitted orders can be cancelled
            // directly at this stage.
            if (order.Status != OrderStatus.Pending)
            {
                throw new InvalidOperationException(
                    $"Cannot cancel order locally in status {order.Status}.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            order.Cancel();

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);
        }
    }
}