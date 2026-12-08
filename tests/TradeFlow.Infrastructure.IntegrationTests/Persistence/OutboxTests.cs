
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Executions.Events;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.IntegrationTests.Fixtures;
using TradeFlow.Infrastructure.Persistence.Repositories;
using Xunit;

namespace TradeFlow.Infrastructure.IntegrationTests.Persistence;

[Collection("SQL Server")]
public sealed class OutboxTests
{
    private readonly SqlServerFixture _fixture;

    public OutboxTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldCreateOutboxMessage()
    {
        var order = CreateExecutedOrder();

        var execution = Assert.Single(order.Executions);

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

        var dbContext = verificationScope.ServiceProvider
            .GetRequiredService<TradeFlowDbContext>();

        var messages = await dbContext.OutboxMessages
            .Where(message =>
                message.Type == "execution.processed.v1")
            .ToListAsync();

        var message = Assert.Single(messages.Where(item =>
        {
            var data = JsonSerializer
                .Deserialize<ExecutionProcessedEvent>(
                    item.Payload);

            return data?.ExecutionId == execution.Id;
        }));

        Assert.Null(message.ProcessedAt);
        Assert.Equal(0, message.RetryCount);

        var integrationEvent = JsonSerializer
            .Deserialize<ExecutionProcessedEvent>(
                message.Payload);

        Assert.NotNull(integrationEvent);
        Assert.Equal(order.Id, integrationEvent.OrderId);
        Assert.Equal(40m, integrationEvent.Quantity);
        Assert.Equal(150m, integrationEvent.Price);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenPersistenceFails_ShouldNotPersistOutboxMessage()
    {
        var order = CreateExecutedOrder();

        var execution = Assert.Single(order.Executions);

        await using (var scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<TradeFlowDbContext>();

            await repository.AddAsync(order);

            dbContext.Entry(order)
                .Property(item => item.Quantity)
                .CurrentValue = -1m;

            await Assert.ThrowsAsync<DbUpdateException>(
                () => unitOfWork.SaveChangesAsync());
        }

        await using var verificationScope =
            _fixture.CreateScope();

        var verificationContext =
            verificationScope.ServiceProvider
                .GetRequiredService<TradeFlowDbContext>();

        Assert.False(
            await verificationContext.Orders
                .AnyAsync(item => item.Id == order.Id));

        var messages = await verificationContext.OutboxMessages
            .Where(message =>
                message.Type == "execution.processed.v1")
            .ToListAsync();

        Assert.DoesNotContain(messages, message =>
        {
            var data = JsonSerializer
                .Deserialize<ExecutionProcessedEvent>(
                    message.Payload);

            return data?.ExecutionId == execution.Id;
        });
    }

    private static Order CreateExecutedOrder()
    {
        var order = Order.Create(
            "AAPL",
            OrderSide.Buy,
            OrderType.Market,
            100m);

        order.MarkSubmitted();

        order.ApplyExecution(
            Execution.Create(
                order.Id,
                "EXEC-OUTBOX",
                40m,
                150m,
                DateTimeOffset.UtcNow));

        return order;
    }
}
