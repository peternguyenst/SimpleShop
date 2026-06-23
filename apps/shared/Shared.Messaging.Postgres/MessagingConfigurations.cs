using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Kernel.Persistence;
using Shared.Messaging;

namespace Shared.Messaging.Postgres;

/// <summary>EF mapping for the transactional-outbox table. Applied by the producing service's DbContext.</summary>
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

/// <summary>EF mapping for the consumer-side inbox/dedup table. Applied by the consuming service's DbContext.</summary>
public sealed class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("inbox_messages");
        builder.HasKey(m => m.EventId);
        builder.Property(m => m.EventId).ValueGeneratedNever();
        builder.Property(m => m.ProcessedAt).IsRequired();
    }
}
