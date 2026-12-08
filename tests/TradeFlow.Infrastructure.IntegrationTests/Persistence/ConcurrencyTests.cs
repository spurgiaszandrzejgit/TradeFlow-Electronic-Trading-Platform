
using Microsoft.Extensions.DependencyInjection;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Exceptions;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.IntegrationTests.Fixtures;
using Xunit;

namespace TradeFlow.Infrastructure.IntegrationTests.Persistence;

[Collection("SQL Server")]
public sealed class ConcurrencyTests
{
    private readonly SqlServerFixture _fixture;

    public ConcurrencyTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConcurrentExecutions_ShouldPreventLostUpdate()
    {
        var order = Order.Create(
            "AAPL",
            OrderSide.Buy,
            OrderType.Market,
            100m);

        order.MarkSubmitted();

        await using (var seedScope = _fixture.CreateScope())
        {
            var repository = seedScope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

            var unitOfWork = seedScope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            await repository.AddAsync(order);
            await unitOfWork.SaveChangesAsync();
        }

        await using var scopeA = _fixture.CreateScope();
        await using var scopeB = _fixture.CreateScope();

        var repositoryA = scopeA.ServiceProvider
            .GetRequiredService<IOrderRepository>();

        var repositoryB = scopeB.ServiceProvider
            .GetRequiredService<IOrderRepository>();

        var unitOfWorkA = scopeA.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var unitOfWorkB = scopeB.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var orderA = await repositoryA.GetByIdAsync(order.Id);
        var orderB = await repositoryB.GetByIdAsync(order.Id);

        Assert.NotNull(orderA);
        Assert.NotNull(orderB);

        orderA.ApplyExecution(
            Execution.Create(
                order.Id,
                "EXEC-A",
                60m,
                150m,
                DateTimeOffset.UtcNow));

        orderB.ApplyExecution(
            Execution.Create(
                order.Id,
                "EXEC-B",
                70m,
                150m,
                DateTimeOffset.UtcNow));

        await unitOfWorkA.SaveChangesAsync();

        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => unitOfWorkB.SaveChangesAsync());

        await using var verificationScope =
            _fixture.CreateScope();

        var verificationRepository =
            verificationScope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

        var persistedOrder =
            await verificationRepository.GetByIdAsync(order.Id);

        Assert.NotNull(persistedOrder);
        Assert.Equal(60m, persistedOrder.FilledQuantity);
        Assert.Single(persistedOrder.Executions);
        Assert.Equal(
            OrderStatus.PartiallyFilled,
            persistedOrder.Status);
    }
}
