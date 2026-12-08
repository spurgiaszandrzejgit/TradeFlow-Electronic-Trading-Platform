
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Infrastructure.Persistence.Repositories;

namespace TradeFlow.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly TradeFlowDbContext _dbContext;

    public UnitOfWork(TradeFlowDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        _dbContext = dbContext;
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
