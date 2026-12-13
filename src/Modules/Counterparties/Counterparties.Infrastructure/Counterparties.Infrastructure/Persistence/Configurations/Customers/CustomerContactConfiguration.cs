using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.ExternalIdentities;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.Sources;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Counterparties.Infrastructure.Persistence.Configurations.Customers;

public sealed class CustomerContactConfiguration : IEntityTypeConfiguration<CustomerContact>
{
    public void Configure(EntityTypeBuilder<CustomerContact> b)
    {

        b.ToTable("CustomerContacts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasConversion(x => x.Value, x => new CustomerContactId(x)).ValueGeneratedOnAdd();
        b.Property(x => x.CustomerId).HasConversion(x => x.Value, x => new CustomerId(x));
        b.Property(x => x.Name).HasMaxLength(300);
        b.Property(x => x.Position).HasMaxLength(200);
        b.Property(x => x.SourceKey).HasMaxLength(200);
        b.Property(x => x.SourceFingerprint).HasMaxLength(64)
            .HasConversion(x => x.HasValue ? x.Value.Value : null, x => x == null ? null : new SourceFingerprint(x));
        b.HasIndex(x => new { x.CustomerId, x.SourceKey }).IsUnique().HasFilter("\"SourceKey\" IS NOT NULL");
        b.HasIndex(x => x.PublicId).IsUnique();
        b.HasIndex(x => x.CustomerId).IsUnique().HasFilter("\"IsPrimary\" AND \"Active\"").HasDatabaseName("UX_CustomerContacts_ActivePrimary");
        b.HasMany(x => x.Channels).WithOne().HasForeignKey(x => x.ContactId).OnDelete(DeleteBehavior.Cascade);
    }
}
