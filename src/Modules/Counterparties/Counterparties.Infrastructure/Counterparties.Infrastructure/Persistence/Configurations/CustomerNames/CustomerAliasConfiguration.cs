using Counterparties.Domain.Customers.Aliases;
using BuildingBlocks.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Counterparties.Infrastructure.Persistence.Configurations.CustomerNames;

/// <summary>Table <c>counterparties.CustomerAliases</c> (CP-004).</summary>
public sealed class CustomerAliasConfiguration : IEntityTypeConfiguration<CustomerAlias>
{
    public void Configure(EntityTypeBuilder<CustomerAlias> b)
    {
        b.ToTable("CustomerAliases");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(CustomerAlias.NameMaxLength);
        b.HasIndex(x => x.CustomerId);
        b.HasSearchText(nameof(CustomerAlias.Name));
    }
}
