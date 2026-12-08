
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using TradeFlow.Infrastructure.Persistence.Repositories;

namespace TradeFlow.Infrastructure.Persistence.Repositories;

public sealed class TradeFlowDbContextFactory
    : IDesignTimeDbContextFactory<TradeFlowDbContext>
{
    public TradeFlowDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "TRADEFLOW_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The TRADEFLOW_CONNECTION_STRING environment " +
                "variable is not configured.");
        }

        var optionsBuilder =
            new DbContextOptionsBuilder<TradeFlowDbContext>();

        optionsBuilder.UseSqlServer(connectionString);

        return new TradeFlowDbContext(optionsBuilder.Options);
    }
}
