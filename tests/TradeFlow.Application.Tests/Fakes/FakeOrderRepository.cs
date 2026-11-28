using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Application.Tests.Fakes
{
    // Provides an in-memory implementation of the order repository
    // for application unit tests.
    internal sealed class FakeOrderRepository : IOrderRepository
    {
        private readonly List<Order> _orders = new();

        public IReadOnlyCollection<Order> Orders =>
            _orders.AsReadOnly();

        public int AddCallCount { get; private set; }

        public CancellationToken LastCancellationToken
        {
            get;
            private set;
        }

        public Exception? AddException { get; set; }

        public Task AddAsync(Order order, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            AddCallCount++;

            LastCancellationToken = cancellationToken;

            if (AddException is not null)
            {
                return Task.FromException(AddException);
            }

            _orders.Add(order);

            return Task.CompletedTask;
        }

        public Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var order = _orders.FirstOrDefault(
                item => item.Id == orderId);

            return Task.FromResult(order);
        }
    }
}