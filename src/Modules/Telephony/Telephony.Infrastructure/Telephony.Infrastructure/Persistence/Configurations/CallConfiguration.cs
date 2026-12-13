using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Telephony.Domain.Calls;
using Telephony.Domain.Calls.ValueObjects;

namespace Telephony.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>telephony.Calls</c> (TEL-001 «Data»).</summary>
public sealed class CallConfiguration : IEntityTypeConfiguration<Call>
{
    public void Configure(EntityTypeBuilder<Call> builder)
    {
        builder.ToTable("Calls");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.BinotelCallId).ValueGeneratedNever();
        builder.Property(x => x.Direction).HasConversion<short>();
        builder.Property(x => x.Outcome).HasConversion<short>();
        builder.Property(x => x.Disposition).HasMaxLength(Call.DispositionMaxLength).IsRequired();
        builder.Property(x => x.ExternalNumber).HasMaxLength(ExternalPhone.MaxLength).IsRequired();
        builder.Property(x => x.ExternalKey).HasMaxLength(ExternalPhone.KeyLength).IsRequired();
        builder.Property(x => x.InternalNumber).HasMaxLength(Call.InternalNumberMaxLength);
        builder.Property(x => x.EmployeeName).HasMaxLength(Call.EmployeeNameMaxLength);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Ignore(x => x.IsMissed);
        builder.Ignore(x => x.HasRecording);

        // Idempotency rules: the webhook, Binotel's retries and the task find a call by its Binotel id; a racing
        // insert fails, never duplicates (R-02).
        builder.HasIndex(x => x.BinotelCallId).IsUnique();
        // Database rules 3: the client card filters by the match key and sorts newest first.
        builder.HasIndex(x => new { x.ExternalKey, x.StartedAt }).IsDescending(false, true);
        // «Телефонія Binotel» groups calls by internal number.
        builder.HasIndex(x => x.InternalNumber);
    }
}
