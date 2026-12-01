using MediatR;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Exceptions;

namespace TradeFlow.Application.Orders.Commands.SubmitOrder
{
    /// <summary>
    /// Records a confirmed order dispatch in the local
    /// order lifecycle.
    /// </summary>
    /// <remarks>
    /// This handler does not send orders to an exchange.
    /// It must only be invoked after dispatch confirmation
    /// from a trusted internal component.
    /// </remarks>
    public sealed class SubmitOrderHandler
        : IRequestHandler<SubmitOrderCommand>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IUnitOfWork _unitOfWork;

        public SubmitOrderHandler(
            IOrderRepository orderRepository,
            IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(orderRepository);
            ArgumentNullException.ThrowIfNull(unitOfWork);

            _orderRepository = orderRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(
            SubmitOrderCommand command,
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

            cancellationToken.ThrowIfCancellationRequested();

            order.MarkSubmitted();

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);
        }
    }
}