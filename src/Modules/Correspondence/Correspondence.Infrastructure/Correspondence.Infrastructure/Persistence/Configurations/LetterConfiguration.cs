using BuildingBlocks.Infrastructure.Database;
using Correspondence.Domain.Letters;
using Correspondence.Domain.Letters.Parts;
using Correspondence.Domain.Letters.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Correspondence.Infrastructure.Persistence.Configurations;

/// <summary>
/// Tables <c>correspondence.Letters</c>, <c>LetterAddresses</c>, <c>LetterAttachments</c> and <c>LetterCopies</c>: the
/// parts are owned by the letter and change only with it.
/// </summary>
public sealed class LetterConfiguration : IEntityTypeConfiguration<Letter>
{
    public void Configure(EntityTypeBuilder<Letter> builder)
    {
        builder.ToTable("Letters");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Key).HasMaxLength(LetterKey.MaxLength).IsRequired();
        builder.Property(x => x.Direction).HasConversion<short>();
        builder.Property(x => x.Placement).HasConversion<short>();
        builder.Property(x => x.Subject).HasMaxLength(Letter.SubjectMaxLength).IsRequired();
        builder.Property(x => x.Snippet).HasMaxLength(Letter.SnippetMaxLength).IsRequired();
        builder.Property(x => x.Body).IsRequired();
        builder.Property(x => x.Correspondents).HasMaxLength(Letter.CorrespondentsMaxLength).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasSearchText(nameof(Letter.Subject), nameof(Letter.Correspondents));

        // D3: the same letter from two mailboxes, or a parallel run, is one row.
        builder.HasIndex(x => x.Key).IsUnique();
        builder.HasIndex(x => x.SentAt).IsDescending();
        builder.HasIndex(x => x.AttachedCustomerId).HasFilter("\"AttachedCustomerId\" IS NOT NULL");
        builder.HasIndex(x => x.AttachedLeadId).HasFilter("\"AttachedLeadId\" IS NOT NULL");

        builder.OwnsMany(x => x.Addresses, Addresses);
        builder.OwnsMany(x => x.Attachments, Attachments);
        builder.OwnsMany(x => x.Copies, Copies);
        builder.Navigation(x => x.Addresses).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Attachments).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Copies).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void Addresses(OwnedNavigationBuilder<Letter, LetterAddress> part)
    {
        part.ToTable("LetterAddresses");
        part.WithOwner().HasForeignKey("LetterId");
        part.Property<long>("Id");
        part.HasKey("Id");
        part.Property(x => x.Role).HasConversion<short>();
        part.Property(x => x.Address).HasMaxLength(EmailAddress.MaxLength).IsRequired();
        part.Property(x => x.Name).HasMaxLength(LetterAddress.NameMaxLength);

        // Cards find their letters by the counterpart's address (R-04).
        part.HasIndex(x => x.Address).HasFilter("\"IsCounterpart\"");
    }

    private static void Attachments(OwnedNavigationBuilder<Letter, LetterAttachment> part)
    {
        part.ToTable("LetterAttachments");
        part.WithOwner().HasForeignKey("LetterId");
        part.Property<long>("Id");
        part.HasKey("Id");
        part.Property(x => x.PartId).HasMaxLength(LetterAttachment.PartIdMaxLength).IsRequired();
        part.Property(x => x.FileName).HasMaxLength(LetterAttachment.FileNameMaxLength).IsRequired();
        part.Property(x => x.ContentType).HasMaxLength(LetterAttachment.ContentTypeMaxLength).IsRequired();
    }

    private static void Copies(OwnedNavigationBuilder<Letter, LetterCopy> part)
    {
        part.ToTable("LetterCopies");
        part.WithOwner().HasForeignKey("LetterId");
        part.Property<long>("Id");
        part.HasKey("Id");
        part.Property(x => x.GmailId).HasMaxLength(LetterCopy.GmailIdMaxLength).IsRequired();

        // Idempotency: a copy is saved once, whatever is read again (R-12).
        part.HasIndex(x => new { x.MailboxId, x.GmailId }).IsUnique();
    }
}
