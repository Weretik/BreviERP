using Counterparties.Domain.Customers.Identifiers;
using Counterparties.Domain.Customers.Notes;
using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Counterparties.Infrastructure.Persistence.Configurations.CustomerTimeline;

/// <summary>Table <c>counterparties.CustomerNotes</c>; a source key is unique within its client (CP-002 R-03).</summary>
public sealed class CustomerNoteConfiguration : IEntityTypeConfiguration<CustomerNote>
{
    public void Configure(EntityTypeBuilder<CustomerNote> b)
    {
        b.ToTable("CustomerNotes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasConversion(x => x.Value, x => new CustomerNoteId(x)).ValueGeneratedOnAdd();
        b.Property(x => x.CustomerId).HasConversion(x => x.Value, x => new CustomerId(x));
        b.Property(x => x.SourceKey).HasMaxLength(CustomerNote.SourceKeyMaxLength);
        b.Property(x => x.Text).HasMaxLength(CustomerNote.TextMaxLength).IsRequired();
        b.Property(x => x.AuthorName).HasMaxLength(CustomerNote.AuthorMaxLength);
        b.Property(x => x.EditedByName).HasMaxLength(CustomerNote.AuthorMaxLength);
        b.Property(x => x.DeletedByName).HasMaxLength(CustomerNote.AuthorMaxLength);
        b.HasIndex(x => x.PublicId).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.SourceKey }).IsUnique().HasFilter("\"SourceKey\" IS NOT NULL");
    }
}
