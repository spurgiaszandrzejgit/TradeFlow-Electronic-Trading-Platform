
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Tests.Fakes;

namespace TradeFlow.Application.Tests.Integration
{
    internal sealed class ApplicationTestContext : IDisposable
    {
        private readonly ServiceProvider _serviceProvider;
        private readonly IServiceScope _scope;

        public FakeOrderRepository OrderRepository { get; } =
            new();

        public FakeOrderReadRepository OrderReadRepository { get; } =
            new();

        public FakeUnitOfWork UnitOfWork { get; } =
            new();

        public ISender Sender { get; }

        public IServiceProvider Services =>
            _scope.ServiceProvider;

        public ApplicationTestContext()
        {
            var services = new ServiceCollection();

            services.AddApplication();

            services.AddScoped<IOrderRepository>(
                _ => OrderRepository);

            services.AddScoped<IOrderReadRepository>(
                _ => OrderReadRepository);

            services.AddScoped<IUnitOfWork>(
                _ => UnitOfWork);

            services.AddScoped(
                typeof(ILogger<>),
                typeof(FakeLogger<>));

            _serviceProvider = services.BuildServiceProvider(
                new ServiceProviderOptions
                {
                    ValidateScopes = true,
                    ValidateOnBuild = true
                });

            _scope = _serviceProvider.CreateScope();

            Sender = Services.GetRequiredService<ISender>();
        }

        public FakeLogger<T> GetLogger<T>()
        {
            return (FakeLogger<T>)
                Services.GetRequiredService<ILogger<T>>();
        }

        public void Dispose()
        {
            _scope.Dispose();

            _serviceProvider.Dispose();
        }
    }
}
