using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shipping.Domain.Addresses;

namespace Shipping.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>shipping.AddressBooks</c>: one per client (SHP-001 «Data»).</summary>
public sealed class AddressBookConfiguration : IEntityTypeConfiguration<AddressBook>
{
    public void Configure(EntityTypeBuilder<AddressBook> builder)
    {
        builder.ToTable("AddressBooks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasMany(x => x.Addresses).WithOne().HasForeignKey("AddressBookId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Addresses).UsePropertyAccessMode(PropertyAccessMode.Field);

        // One book per client: a racing first address of the same client fails, never makes two books.
        builder.HasIndex(x => x.CustomerId).IsUnique();
    }
}
