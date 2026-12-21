using BuildingBlocks.Infrastructure.Database;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.ExternalIdentities;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Domain.Customers.Sources;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Counterparties.Infrastructure.Persistence.Configurations.Customers;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {

        b.ToTable("Customers", t => { t.HasCheckConstraint("CK_Customers_Revision", "\"Revision\" > 0"); t.HasCheckConstraint("CK_Customers_Kind", "\"Kind\" IN ('organization','person')"); });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasConversion(x => x.Value, x => new CustomerId(x)).ValueGeneratedOnAdd();
        b.Property(x => x.OwnerId).HasConversion(x => x.Value, x => new UserId(x));
        b.Property(x => x.MergedIntoId).HasConversion(x => x.HasValue ? x.Value.Value : (long?)null, x => x.HasValue ? new CustomerId(x.Value) : null);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.MergedIntoId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Kind).HasMaxLength(20);
        b.Property(x => x.DisplayName).HasMaxLength(300);
        b.Property(x => x.NormalizedName).HasMaxLength(300);
        b.Property(x => x.LegalName).HasMaxLength(500);
        b.Property(x => x.TaxIdentity).HasMaxLength(80);
        b.Property(x => x.Revision).IsConcurrencyToken();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.HasIndex(x => new { x.OwnerId, x.Active, x.UpdatedAt });
        b.HasIndex(x => x.NormalizedName);
        b.HasIndex(x => x.TaxIdentity);
        // CP-002 R-09: the list's search finds a client by «Вид діяльності» too.
        b.HasSearchText(nameof(Customer.NormalizedName), nameof(Customer.TaxIdentity), nameof(Customer.ActivityType));
        b.Property(x => x.ActivityType).HasMaxLength(CustomerProfile.ActivityMaxLength);
        b.Property(x => x.EmployeeCount).HasMaxLength(EmployeeCount.MaxLength)
            .HasConversion(x => x.HasValue ? x.Value.Value : null, x => x == null ? null : EmployeeCount.FromStored(x));
        b.Property(x => x.ProfileSourceFingerprint).HasMaxLength(64)
            .HasConversion(x => x.HasValue ? x.Value.Value : null, x => x == null ? null : new SourceFingerprint(x));
        b.Ignore(x => x.Profile);
        // CP-002 R-10: a staff id without a foreign key (Identity is another module) and its name as saved.
        b.Property(x => x.ResponsibleUserId).HasConversion(x => x.HasValue ? x.Value.Value : (int?)null,
            x => x == null ? null : new UserId(x.Value));
        b.Property(x => x.ResponsibleName).HasMaxLength(CustomerResponsible.NameMaxLength);
        b.Property(x => x.ResponsibleSourceFingerprint).HasMaxLength(64)
            .HasConversion(x => x.HasValue ? x.Value.Value : null, x => x == null ? null : new SourceFingerprint(x));
        b.Ignore(x => x.Responsible);
        b.HasMany(x => x.Contacts).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.ExternalIdentities).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.SourceFingerprint).HasMaxLength(64)
            .HasConversion(x => x.HasValue ? x.Value.Value : null, x => x == null ? null : new SourceFingerprint(x));
        // CP-002: notes and history lines go with their client; history is append-only and never loaded with it.
        b.HasMany(x => x.Notes).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.RecordedChanges).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        // CP-003: files go with their client; a command loads only the not deleted ones.
        b.HasMany(x => x.Files).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Files).HasField("_files").UsePropertyAccessMode(PropertyAccessMode.Field);
        // CP-004: legal entities and alternative names go with their client.
        b.HasMany(x => x.LegalEntities).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Aliases).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        b.Ignore(x => x.ActiveFiles);
        b.Ignore(x => x.ActiveNotes);
        b.Navigation(x => x.RecordedChanges).HasField("_changes").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
