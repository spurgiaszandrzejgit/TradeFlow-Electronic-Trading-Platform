
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.IntegrationTests.Fixtures;
using TradeFlow.Infrastructure.Persistence.Repositories;
using Xunit;

namespace TradeFlow.Infrastructure.IntegrationTests.Persistence;

[Collection("SQL Server")]
public sealed class UnitOfWorkTests
{
    private readonly SqlServerFixture _fixture;

    public UnitOfWorkTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldPersistTrackedChanges()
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

            order.MarkSubmitted();

            await unitOfWork.SaveChangesAsync();
        }

        await using var verificationScope =
            _fixture.CreateScope();

        var repositoryForVerification =
            verificationScope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

        var persistedOrder =
            await repositoryForVerification.GetByIdAsync(order.Id);

        Assert.NotNull(persistedOrder);
        Assert.Equal(OrderStatus.Submitted, persistedOrder.Status);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenConstraintFails_ShouldRollbackAllChanges()
    {
        var validOrder = Order.Create(
            "AAPL",
            OrderSide.Buy,
            OrderType.Market,
            100m);

        var invalidOrder = Order.Create(
            "MSFT",
            OrderSide.Buy,
            OrderType.Market,
            100m);

        await using (var scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<TradeFlowDbContext>();

            await repository.AddAsync(validOrder);
            await repository.AddAsync(invalidOrder);

            // Bypass domain validation to trigger a database constraint.
            dbContext.Entry(invalidOrder)
                .Property(order => order.Quantity)
                .CurrentValue = -1m;

            await Assert.ThrowsAsync<DbUpdateException>(
                () => unitOfWork.SaveChangesAsync());
        }

        await using var verificationScope =
            _fixture.CreateScope();

        var verificationRepository =
            verificationScope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

        Assert.Null(
            await verificationRepository.GetByIdAsync(validOrder.Id));

        Assert.Null(
            await verificationRepository.GetByIdAsync(invalidOrder.Id));
    }
}
