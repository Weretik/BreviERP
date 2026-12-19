using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shipping.Domain.Sync;

namespace Shipping.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>shipping.TrackingSyncs</c>: one row, id 1 (SHP-001 «Data»).</summary>
public sealed class TrackingSyncConfiguration : IEntityTypeConfiguration<TrackingSync>
{
    public void Configure(EntityTypeBuilder<TrackingSync> builder)
    {
        builder.ToTable("TrackingSyncs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LastError).HasMaxLength(TrackingSync.LastErrorMaxLength);
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
