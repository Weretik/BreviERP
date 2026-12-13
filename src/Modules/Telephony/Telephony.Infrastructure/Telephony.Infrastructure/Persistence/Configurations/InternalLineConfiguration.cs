using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Telephony.Domain.Lines;

namespace Telephony.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>telephony.InternalLines</c> (TEL-001 «Data»); the staff member is an Identity user, no FK.</summary>
public sealed class InternalLineConfiguration : IEntityTypeConfiguration<InternalLine>
{
    public void Configure(EntityTypeBuilder<InternalLine> builder)
    {
        builder.ToTable("InternalLines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Number).HasMaxLength(InternalNumber.MaxLength).IsRequired();
        builder.Property(x => x.StaffName).HasMaxLength(InternalLine.StaffNameMaxLength).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => x.Number).IsUnique();
    }
}
