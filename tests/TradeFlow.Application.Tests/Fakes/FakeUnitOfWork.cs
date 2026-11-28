using TradeFlow.Application.Abstractions.Persistence;

namespace TradeFlow.Application.Tests.Fakes
{
    // Provides a test implementation of the unit of work
    // with invocation tracking and failure simulation.
    internal sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveChangesCallCount { get; private set; }
        public Action? OnSaveChanges { get; set; }

        public CancellationToken LastCancellationToken
        {
            get;
            private set;
        }

        public Exception? SaveException { get; set; }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SaveChangesCallCount++;

            LastCancellationToken = cancellationToken;

            if (SaveException is not null)
            {
                return Task.FromException(SaveException);
            }

            OnSaveChanges?.Invoke();

            return Task.CompletedTask;
        }
    }
}