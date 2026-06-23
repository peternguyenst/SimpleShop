using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Kernel.Persistence;
using Shared.Messaging;

namespace Ordering.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the Shared.Messaging <see cref="OutboxMessage"/> to this service's DB. The dispatcher in
/// Ordering.Worker polls unsent rows (ProcessedAt == null) and publishes them to Kafka.
/// </summary>
public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Type).HasMaxLength(StringLengths.Medium).IsRequired();
        // The serialized envelope can be large -> unbounded text rather than a bounded varchar.
        builder.Property(m => m.Payload).HasColumnType("text").IsRequired();
        builder.Property(m => m.OccurredAt).IsRequired();
        builder.Property(m => m.ProcessedAt);

        // The dispatcher scans for pending (unsent) rows oldest-first.
        builder.HasIndex(m => m.ProcessedAt);
    }
}
