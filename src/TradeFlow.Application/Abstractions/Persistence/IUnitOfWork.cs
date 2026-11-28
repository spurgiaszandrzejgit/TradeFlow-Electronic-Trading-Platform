

namespace TradeFlow.Application.Abstractions.Persistence
{
    public interface IUnitOfWork
    {
        // Saves all pending changes as a single unit of work.
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
