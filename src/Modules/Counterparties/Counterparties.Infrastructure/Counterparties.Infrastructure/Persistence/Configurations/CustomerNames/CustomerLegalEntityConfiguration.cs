using Counterparties.Domain.Customers.LegalEntities;
using BuildingBlocks.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Counterparties.Infrastructure.Persistence.Configurations.CustomerNames;

/// <summary>
/// Table <c>counterparties.CustomerLegalEntities</c> (CP-004). The code has no unique index, because old cards may share
/// one: a changed code is checked under an advisory lock in <c>CustomerWriteSession</c>. One primary per card is kept by
/// the root under its row lock and revision.
/// </summary>
public sealed class CustomerLegalEntityConfiguration : IEntityTypeConfiguration<CustomerLegalEntity>
{
    public void Configure(EntityTypeBuilder<CustomerLegalEntity> b)
    {
        b.ToTable("CustomerLegalEntities");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(LegalEntityDetails.NameMaxLength);
        b.Property(x => x.TaxCode).HasMaxLength(LegalEntityDetails.TaxCodeMaxLength);
        b.Property(x => x.Iban).HasMaxLength(LegalEntityDetails.IbanMaxLength);
        b.Property(x => x.Address).HasMaxLength(LegalEntityDetails.AddressMaxLength);
        b.Ignore(x => x.Details);
        b.HasIndex(x => x.CustomerId);
        b.HasIndex(x => x.TaxCode);
        b.HasSearchText(nameof(CustomerLegalEntity.Name), nameof(CustomerLegalEntity.TaxCode));
    }
}
