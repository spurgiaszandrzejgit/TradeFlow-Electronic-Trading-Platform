
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration
    : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", table =>
        {
            table.HasCheckConstraint(
                "CK_Orders_Quantity",
                "[Quantity] > 0");

            table.HasCheckConstraint(
                "CK_Orders_FilledQuantity",
                "[FilledQuantity] >= 0 AND " +
                "[FilledQuantity] <= [Quantity]");

            table.HasCheckConstraint(
                "CK_Orders_LimitPrice",
                "([Type] = 'Limit' AND " +
                "[LimitPrice] IS NOT NULL AND " +
                "[LimitPrice] > 0) OR " +
                "([Type] = 'Market' AND " +
                "[LimitPrice] IS NULL)");
        });

        // Primary key
        builder.HasKey(order => order.Id);

        builder.Property(order => order.Id)
            .ValueGeneratedNever();

        // Instrument symbol
        builder.Property(order => order.Symbol)
            .HasMaxLength(32)
            .IsRequired();

        // Order side
        builder.Property(order => order.Side)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        // Order type
        builder.Property(order => order.Type)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        // Original order quantity
        builder.Property(order => order.Quantity)
            .HasPrecision(28, 8)
            .IsRequired();

        // Optional limit price
        builder.Property(order => order.LimitPrice)
            .HasPrecision(28, 8)
            .IsRequired(false);

        // Order status
        builder.Property(order => order.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // Cumulative executed quantity
        builder.Property(order => order.FilledQuantity)
            .HasPrecision(28, 8)
            .IsRequired();

        // Creation timestamp
        builder.Property(order => order.CreatedAt)
            .HasPrecision(7)
            .IsRequired();

        // Calculated properties
        builder.Ignore(order => order.RemainingQuantity);
        builder.Ignore(order => order.TotalExecutedValue);
        builder.Ignore(order => order.AverageExecutionPrice);
        builder.Ignore(order => order.IsTerminal);
        builder.Ignore(order => order.ActiveQuantity);

        // Order-to-executions relationship
        builder.HasMany(order => order.Executions)
            .WithOne()
            .HasForeignKey(execution => execution.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Use the private backing field
        builder.Navigation(order => order.Executions)
            .HasField("_executions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Indexes
        builder.HasIndex(order => order.CreatedAt)
            .HasDatabaseName("IX_Orders_CreatedAt");

        builder.HasIndex(order => new
        {
            order.Status,
            order.CreatedAt
        })
            .HasDatabaseName("IX_Orders_Status_CreatedAt");

        builder.HasIndex(order => new
        {
            order.Symbol,
            order.CreatedAt
        })
            .HasDatabaseName("IX_Orders_Symbol_CreatedAt");
    }
}
