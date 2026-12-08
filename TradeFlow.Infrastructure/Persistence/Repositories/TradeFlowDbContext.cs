
using Microsoft.EntityFrameworkCore;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Infrastructure.Persistence.Repositories;

public sealed class TradeFlowDbContext : DbContext
{
    public TradeFlowDbContext(
        DbContextOptions<TradeFlowDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(TradeFlowDbContext).Assembly);
    }
}
