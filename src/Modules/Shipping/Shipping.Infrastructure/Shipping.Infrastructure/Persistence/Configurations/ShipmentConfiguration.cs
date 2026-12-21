using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shipping.Domain.Shipments;
using Shipping.Domain.Shipments.Tracking;

namespace Shipping.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>shipping.Shipments</c> (SHP-001 «Data»).</summary>
public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("Shipments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.WaybillNumber).HasMaxLength(WaybillNumber.Length).IsRequired();
        builder.ComplexProperty(x => x.Details, b =>
        {
            b.Property(x => x.SentOn).HasColumnName("SentOn");
            b.Property(x => x.Seats).HasColumnName("Seats");
            b.Property(x => x.Comment).HasMaxLength(ShipmentDetails.CommentMaxLength).HasColumnName("Comment");
        });
        builder.ComplexProperty(x => x.Address, b => AddressContentMapping.Map(b, "Address"));
        builder.Property(x => x.LegalEntityName).HasMaxLength(ShipmentLegalEntity.NameMaxLength);
        builder.Property(x => x.LegalEntityTaxCode).HasMaxLength(ShipmentLegalEntity.TaxCodeMaxLength);
        builder.Property(x => x.State).HasConversion<short>();
        builder.Property(x => x.StatusCode).HasMaxLength(WaybillStatus.CodeMaxLength);
        builder.Property(x => x.StatusText).HasMaxLength(WaybillStatus.TextMaxLength);
        builder.Property(x => x.RequestHash).HasMaxLength(64);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Ignore(x => x.IsFinal);

        // A waybill is in the CRM once: a racing second «Додати ТТН» fails, never duplicates (R-03).
        builder.HasIndex(x => x.WaybillNumber).IsUnique();
        // Idempotency rules: a repeated «Додати ТТН» finds the first shipment by its request id.
        builder.HasIndex(x => x.RequestId).IsUnique().HasFilter("\"RequestId\" IS NOT NULL");
        // Database rules 3: the card lists a client's shipments; the task picks unfinished ones, the longest unchecked first.
        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => new { x.State, x.CheckedAt });
    }
}
