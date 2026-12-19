using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.Files;
using Counterparties.Domain.Customers.Identifiers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Counterparties.Infrastructure.Persistence.Configurations.CustomerTimeline;

/// <summary>Table <c>counterparties.CustomerFiles</c> (CP-003); a deleted file keeps its row.</summary>
public sealed class CustomerFileConfiguration : IEntityTypeConfiguration<CustomerFile>
{
    public void Configure(EntityTypeBuilder<CustomerFile> b)
    {
        b.ToTable("CustomerFiles", t => t.HasCheckConstraint("CK_CustomerFiles_Bytes", "\"Bytes\" > 0"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasConversion(x => x.Value, x => new CustomerFileId(x)).ValueGeneratedOnAdd();
        b.Property(x => x.CustomerId).HasConversion(x => x.Value, x => new CustomerId(x));
        b.Property(x => x.Name).HasMaxLength(CustomerFile.NameMaxLength).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(CustomerFile.ContentTypeMaxLength).IsRequired();
        b.Property(x => x.StorageKey).HasMaxLength(CustomerFile.StorageKeyMaxLength).IsRequired();
        b.Property(x => x.UploadedBy).HasConversion(x => x.Value, x => new UserId(x));
        b.Property(x => x.DeletedBy).HasConversion(x => x.HasValue ? x.Value.Value : (int?)null,
            x => x.HasValue ? new UserId(x.Value) : null);
        b.Ignore(x => x.IsDeleted);
        b.HasIndex(x => x.PublicId).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.UploadedAt }).HasFilter("\"DeletedAt\" IS NULL");
    }
}
