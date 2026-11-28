using System;
using System.Collections.Generic;
using System.Text;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Application.Abstractions.Persistence
{
    public interface IOrderRepository
    {
        // Changes are committed separately.
        Task AddAsync(Order order, CancellationToken cancellationToken = default);

        /// Retrieves an order aggregate with its executions.
        /// Returns null when the order does not exist.
        Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    }
}
