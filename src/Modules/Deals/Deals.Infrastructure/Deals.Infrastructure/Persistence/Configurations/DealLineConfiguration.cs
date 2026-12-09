using Deals.Domain.Deals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deals.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>deals.DealLines</c>: lines of a deal, replaced as a whole by a newer KeepinCRM snapshot.</summary>
public sealed class DealLineConfiguration : IEntityTypeConfiguration<DealLine>
{
    public void Configure(EntityTypeBuilder<DealLine> builder)
    {
        builder.ToTable("DealLines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Title).HasMaxLength(DealLine.TitleMaxLength).IsRequired();
        builder.Property(x => x.Sku).HasMaxLength(DealLine.SkuMaxLength);
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.Price).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.DealId, x.Position });
    }
}
