
using Microsoft.EntityFrameworkCore;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository : IOrderRepository
{
    private readonly TradeFlowDbContext _dbContext;

    public OrderRepository(TradeFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(
        Order order,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        await _dbContext.Orders.AddAsync(
            order,
            cancellationToken);
    }

    public Task<Order?> GetByIdAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Orders
            .Include(order => order.Executions)
            .SingleOrDefaultAsync(
                order => order.Id == orderId,
                cancellationToken);
    }
}
