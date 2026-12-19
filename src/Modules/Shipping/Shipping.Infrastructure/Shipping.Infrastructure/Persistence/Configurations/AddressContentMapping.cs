using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shipping.Domain.Addresses.Content;

namespace Shipping.Infrastructure.Persistence.Configurations;

/// <summary>
/// The columns of <see cref="AddressContent"/>, shared by an address and a shipment's copy of it; <paramref name="prefix"/>
/// is empty for <c>DeliveryAddresses</c> and «Address» for <c>Shipments</c>.
/// </summary>
internal static class AddressContentMapping
{
    public static void Map(ComplexPropertyBuilder<AddressContent> b, string prefix)
    {
        b.Property(x => x.Kind).HasConversion<short>().HasColumnName(prefix + "Kind");
        b.Property(x => x.City).HasMaxLength(AddressContent.CityMaxLength).IsRequired().HasColumnName(prefix + "City");
        b.Property(x => x.Point).HasMaxLength(AddressContent.PointMaxLength).IsRequired().HasColumnName(prefix + "Point");
        b.Property(x => x.RecipientName).HasMaxLength(AddressContent.RecipientMaxLength).IsRequired()
            .HasColumnName(prefix + "RecipientName");
        b.Property(x => x.RecipientPhone).HasMaxLength(RecipientPhone.Length).IsRequired()
            .HasColumnName(prefix + "RecipientPhone");
        b.Property(x => x.Label).HasMaxLength(AddressContent.LabelMaxLength).HasColumnName(prefix + "Label");
        b.Property(x => x.Comment).HasMaxLength(AddressContent.CommentMaxLength).HasColumnName(prefix + "Comment");
    }
}
