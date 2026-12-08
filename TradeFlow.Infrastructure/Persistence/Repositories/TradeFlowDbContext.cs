
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TradeFlow.Application.Executions.Events;
using TradeFlow.Domain.Entities;
using TradeFlow.Infrastructure.Persistence.Outbox;

namespace TradeFlow.Infrastructure.Persistence.Repositories;

public sealed class TradeFlowDbContext : DbContext
{
    public TradeFlowDbContext(
        DbContextOptions<TradeFlowDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OutboxMessage> OutboxMessages =>
        Set<OutboxMessage>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(TradeFlowDbContext).Assembly);
    }

    public override int SaveChanges(
        bool acceptAllChangesOnSuccess)
    {
        AddOutboxMessages();

        return base.SaveChanges(
            acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        AddOutboxMessages();

        return base.SaveChangesAsync(
            acceptAllChangesOnSuccess,
            cancellationToken);
    }

    private void AddOutboxMessages()
    {
        ChangeTracker.DetectChanges();

        var executions = ChangeTracker
            .Entries<Execution>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .ToList();

        var pendingMessages = ChangeTracker
            .Entries<OutboxMessage>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .ToList();

        foreach (var execution in executions)
        {
            var integrationEvent = new ExecutionProcessedEvent(
                execution.Id,
                execution.OrderId,
                execution.ExternalExecutionId,
                execution.Quantity,
                execution.Price,
                execution.ExecutedAt);

            var payload = JsonSerializer.Serialize(
                integrationEvent);

            const string eventType = "execution.processed.v1";

            var alreadyTracked = pendingMessages.Any(message =>
                message.Type == eventType &&
                message.Payload == payload);

            if (alreadyTracked)
            {
                continue;
            }

            var outboxMessage = OutboxMessage.Create(
                eventType,
                payload);

            OutboxMessages.Add(outboxMessage);

            pendingMessages.Add(outboxMessage);
        }
    }
}
