
using Xunit;

namespace TradeFlow.Infrastructure.IntegrationTests.Fixtures;

[CollectionDefinition("SQL Server")]
public sealed class SqlServerCollection
    : ICollectionFixture<SqlServerFixture>
{
}
