
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TradeFlow.Infrastructure.Persistence.Outbox;

namespace TradeFlow.Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration
    : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(
        EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.Id)
            .ValueGeneratedNever();

        builder.Property(message => message.Type)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(message => message.Payload)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        builder.Property(message => message.OccurredAt)
            .HasPrecision(7)
            .IsRequired();

        builder.Property(message => message.ProcessedAt)
            .HasPrecision(7);

        builder.Property(message => message.RetryCount)
            .IsRequired();

        builder.Property(message => message.Error)
            .HasMaxLength(2000);

        builder.HasIndex(message => new
        {
            message.OccurredAt,
            message.Id
        })
            .HasFilter("[ProcessedAt] IS NULL")
            .HasDatabaseName("IX_OutboxMessages_Pending");
    }
}
