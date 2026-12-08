
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Infrastructure.Persistence.Configurations;

internal sealed class ExecutionConfiguration
    : IEntityTypeConfiguration<Execution>
{
    public void Configure(EntityTypeBuilder<Execution> builder)
    {
        builder.ToTable("Executions", table =>
        {
            table.HasCheckConstraint(
                "CK_Executions_Quantity",
                "[Quantity] > 0");

            table.HasCheckConstraint(
                "CK_Executions_Price",
                "[Price] > 0");
        });

        // Primary key
        builder.HasKey(execution => execution.Id);

        builder.Property(execution => execution.Id)
            .ValueGeneratedNever();

        // Associated order identifier
        builder.Property(execution => execution.OrderId)
            .IsRequired();

        // External execution identifier
        builder.Property(execution => execution.ExternalExecutionId)
            .HasMaxLength(128)
            .UseCollation("Latin1_General_100_BIN2")
            .IsRequired();

        // Executed quantity
        builder.Property(execution => execution.Quantity)
            .HasPrecision(28, 8)
            .IsRequired();

        // Execution price
        builder.Property(execution => execution.Price)
            .HasPrecision(28, 8)
            .IsRequired();

        // Execution timestamp
        builder.Property(execution => execution.ExecutedAt)
            .HasPrecision(7)
            .IsRequired();

        // Calculated property
        builder.Ignore(execution => execution.NotionalValue);

        // Prevent duplicate executions within the same order
        builder.HasIndex(execution => new
        {
            execution.OrderId,
            execution.ExternalExecutionId
        })
            .IsUnique()
            .HasDatabaseName(
                "UX_Executions_OrderId_ExternalExecutionId");
    }
}
