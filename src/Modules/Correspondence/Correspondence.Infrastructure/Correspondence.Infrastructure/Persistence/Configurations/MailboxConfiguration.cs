using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Domain.Mailboxes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Correspondence.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>correspondence.Mailboxes</c>; the owner is an Identity user, no FK.</summary>
public sealed class MailboxConfiguration : IEntityTypeConfiguration<Mailbox>
{
    /// <summary>An encrypted Google token is about 500 characters.</summary>
    private const int TokenMaxLength = 4000;

    public void Configure(EntityTypeBuilder<Mailbox> builder)
    {
        builder.ToTable("Mailboxes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.OwnerName).HasMaxLength(Mailbox.OwnerNameMaxLength).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(EmailAddress.MaxLength).IsRequired();
        builder.Property(x => x.ProtectedRefreshToken).HasMaxLength(TokenMaxLength);
        builder.Property(x => x.LastError).HasMaxLength(Mailbox.LastErrorMaxLength);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Ignore(x => x.IsConnected);
        builder.Ignore(x => x.IsHistoryComplete);

        // R-10: one row per address, one connected mailbox per person; a race fails, never makes two.
        builder.HasIndex(x => x.Address).IsUnique();
        builder.HasIndex(x => x.OwnerId).IsUnique().HasFilter("\"ProtectedRefreshToken\" IS NOT NULL")
            .HasDatabaseName("IX_Mailboxes_OwnerId_Connected");
    }
}
