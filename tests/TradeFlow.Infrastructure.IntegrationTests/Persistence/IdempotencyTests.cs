
using Microsoft.Extensions.DependencyInjection;
using TradeFlow.Application.Abstractions.Persistence;
using TradeFlow.Application.Orders.Commands.ProcessExecution;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.IntegrationTests.Fixtures;
using Xunit;

namespace TradeFlow.Infrastructure.IntegrationTests.Persistence;

[Collection("SQL Server")]
public sealed class IdempotencyTests
{
    private readonly SqlServerFixture _fixture;

    public IdempotencyTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task IdenticalExecution_ShouldBeProcessedOnlyOnce()
    {
        var orderId = await CreateSubmittedOrderAsync();

        var command = new ProcessExecutionCommand(
            orderId,
            "EXEC-001",
            40m,
            150m,
            DateTimeOffset.UtcNow);

        await ProcessExecutionAsync(command);
        await ProcessExecutionAsync(command);

        await using var scope = _fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IOrderRepository>();

        var order = await repository.GetByIdAsync(orderId);

        Assert.NotNull(order);
        Assert.Single(order.Executions);
        Assert.Equal(40m, order.FilledQuantity);
    }

    [Fact]
    public async Task ConflictingExecution_ShouldBeRejected()
    {
        var orderId = await CreateSubmittedOrderAsync();

        var command = new ProcessExecutionCommand(
            orderId,
            "EXEC-002",
            40m,
            150m,
            DateTimeOffset.UtcNow);

        await ProcessExecutionAsync(command);

        var conflictingCommand = command with
        {
            Quantity = 50m
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => ProcessExecutionAsync(conflictingCommand));

        await using var scope = _fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IOrderRepository>();

        var order = await repository.GetByIdAsync(orderId);

        Assert.NotNull(order);
        Assert.Single(order.Executions);
        Assert.Equal(40m, order.FilledQuantity);
    }

    private async Task<Guid> CreateSubmittedOrderAsync()
    {
        await using var scope = _fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IOrderRepository>();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var order = Order.Create(
            "AAPL",
            OrderSide.Buy,
            OrderType.Market,
            100m);

        order.MarkSubmitted();

        await repository.AddAsync(order);
        await unitOfWork.SaveChangesAsync();

        return order.Id;
    }

    private async Task ProcessExecutionAsync(
        ProcessExecutionCommand command)
    {
        await using var scope = _fixture.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IOrderRepository>();

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var handler = new ProcessExecutionHandler(
            repository,
            unitOfWork);

        await handler.Handle(command);
    }
}
