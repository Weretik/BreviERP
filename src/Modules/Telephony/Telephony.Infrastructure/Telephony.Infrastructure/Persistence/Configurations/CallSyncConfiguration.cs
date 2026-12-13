using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Telephony.Domain.Sync;

namespace Telephony.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>telephony.CallSyncs</c>: one row, id 1 (TEL-001 «Data»).</summary>
public sealed class CallSyncConfiguration : IEntityTypeConfiguration<CallSync>
{
    public void Configure(EntityTypeBuilder<CallSync> builder)
    {
        builder.ToTable("CallSyncs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LastError).HasMaxLength(CallSync.LastErrorMaxLength);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Ignore(x => x.IsHistoryComplete);
    }
}
