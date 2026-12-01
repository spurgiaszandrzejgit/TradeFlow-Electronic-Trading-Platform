using MediatR;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Exceptions;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Application.Orders.Commands.ProcessExecution
{
    /// <summary>
    /// Applies an external trade execution to an existing order.
    /// </summary>
    /// <remarks>
    /// Identical duplicate executions are ignored.
    /// Conflicting executions are rejected by the domain aggregate.
    /// </remarks>
    public sealed class ProcessExecutionHandler
        : IRequestHandler<ProcessExecutionCommand>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IUnitOfWork _unitOfWork;

        public ProcessExecutionHandler(
            IOrderRepository orderRepository,
            IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(orderRepository);
            ArgumentNullException.ThrowIfNull(unitOfWork);

            _orderRepository = orderRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task Handle(
            ProcessExecutionCommand command,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(command);

            cancellationToken.ThrowIfCancellationRequested();

            var execution = Execution.Create(
                command.OrderId,
                command.ExternalExecutionId,
                command.Quantity,
                command.Price,
                command.ExecutedAt);

            var order = await _orderRepository.GetByIdAsync(
                command.OrderId,
                cancellationToken);

            if (order is null)
            {
                throw new OrderNotFoundException(command.OrderId);
            }

            cancellationToken.ThrowIfCancellationRequested();

            var previousExecutionCount = order.Executions.Count;

            order.ApplyExecution(execution);

            if (order.Executions.Count == previousExecutionCount)
            {
                return;
            }

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);
        }
    }
}