using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shipping.Domain.Addresses;

namespace Shipping.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>shipping.DeliveryAddresses</c>, a part of the address book (SHP-001 «Data»).</summary>
public sealed class DeliveryAddressConfiguration : IEntityTypeConfiguration<DeliveryAddress>
{
    public void Configure(EntityTypeBuilder<DeliveryAddress> builder)
    {
        builder.ToTable("DeliveryAddresses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.ComplexProperty(x => x.Content, b => AddressContentMapping.Map(b, string.Empty));
        builder.Property(x => x.RequestHash).HasMaxLength(64);

        // Idempotency rules: a repeated «Додати адресу» finds the first address by its request id.
        builder.HasIndex(x => x.RequestId).IsUnique().HasFilter("\"RequestId\" IS NOT NULL");
    }
}
