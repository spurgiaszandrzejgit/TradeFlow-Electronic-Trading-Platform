
using Microsoft.Extensions.DependencyInjection;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.IntegrationTests.Fixtures;
using Xunit;

namespace TradeFlow.Infrastructure.IntegrationTests.Persistence;

[Collection("SQL Server")]
public sealed class OrderRepositoryTests
{
    private readonly SqlServerFixture _fixture;

    public OrderRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AddAsync_ShouldPersistOrder()
    {
        var order = Order.Create(
            "AAPL",
            OrderSide.Buy,
            OrderType.Market,
            100m);

        await using (var scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            await repository.AddAsync(order);
            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationScope =
            _fixture.CreateScope();

        var verificationRepository =
            verificationScope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

        var persistedOrder =
            await verificationRepository.GetByIdAsync(order.Id);

        Assert.NotNull(persistedOrder);
        Assert.Equal(order.Id, persistedOrder.Id);
        Assert.Equal("AAPL", persistedOrder.Symbol);
        Assert.Equal(100m, persistedOrder.Quantity);
        Assert.Equal(OrderStatus.Pending, persistedOrder.Status);
    }

    [Fact]
    public async Task GetByIdAsync_WhenOrderDoesNotExist_ShouldReturnNull()
    {
        await using var scope = _fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IOrderRepository>();

        var result = await repository.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldLoadExecutions()
    {
        var order = Order.Create(
            "MSFT",
            OrderSide.Buy,
            OrderType.Market,
            100m);

        order.MarkSubmitted();

        order.ApplyExecution(
            Execution.Create(
                order.Id,
                "EXEC-001",
                40m,
                150m,
                DateTimeOffset.UtcNow));

        await using (var scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            await repository.AddAsync(order);
            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationScope =
            _fixture.CreateScope();

        var verificationRepository =
            verificationScope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

        var persistedOrder =
            await verificationRepository.GetByIdAsync(order.Id);

        Assert.NotNull(persistedOrder);
        Assert.Single(persistedOrder.Executions);
        Assert.Equal(40m, persistedOrder.FilledQuantity);
        Assert.Equal(60m, persistedOrder.RemainingQuantity);
        Assert.Equal(150m, persistedOrder.AverageExecutionPrice);
        Assert.Equal(
            OrderStatus.PartiallyFilled,
            persistedOrder.Status);
    }
}
