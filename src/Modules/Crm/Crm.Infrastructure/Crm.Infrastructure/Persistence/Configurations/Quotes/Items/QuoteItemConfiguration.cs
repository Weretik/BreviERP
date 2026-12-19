using Crm.Domain.Quotes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Crm.Domain.Quotes.Items;


namespace Crm.Infrastructure.Persistence.Configurations.Quotes.Items;

public sealed class QuoteItemConfiguration : IEntityTypeConfiguration<QuoteItem>
{
    public void Configure(EntityTypeBuilder<QuoteItem> b)
    {
        b.ToTable("QuoteItems", t =>
        {
            t.HasCheckConstraint("CK_QuoteItems_Position", "\"Position\" >= 0");
            t.HasCheckConstraint("CK_QuoteItems_Product",
                "(\"Kind\" IN ('OneOffPpe', 'Embroidery', 'Decoration') AND \"ProductId\" IS NULL) OR \"Kind\" = 'CustomSewing' OR " +
                "(\"Kind\" NOT IN ('OneOffPpe', 'CustomSewing', 'Embroidery', 'Decoration') AND \"ProductId\" IS NOT NULL)");
            t.HasCheckConstraint("CK_QuoteItems_Embroidery",
                "(\"Kind\" = 'Embroidery') = (\"EmbroideryCalculationId\" IS NOT NULL)");
            t.HasCheckConstraint("CK_QuoteItems_Decoration",
                "(\"Kind\" = 'Decoration') = (\"DecorationKind\" IS NOT NULL) AND " +
                "(\"DecorationKind\" IS NOT NULL OR \"DecorationQuantity\" IS NULL) AND " +
                "(\"DecorationKind\" IS NULL) = (\"DecorationUnitPrice\" IS NULL) AND " +
                "(\"DecorationQuantity\" IS NULL OR \"DecorationQuantity\" > 0) AND " +
                "(\"DecorationUnitPrice\" IS NULL OR \"DecorationUnitPrice\" > 0)");
            t.HasCheckConstraint("CK_QuoteItems_Included",
                "(\"IncludedEmbroideryPrice\" IS NULL OR \"IncludedEmbroideryPrice\" >= 0) AND " +
                "(\"IncludedPrintPrice\" IS NULL OR \"IncludedPrintPrice\" >= 0) AND " +
                "(\"Kind\" NOT IN ('Embroidery', 'Decoration') OR " +
                "(\"IncludedEmbroideryPrice\" IS NULL AND \"IncludedPrintPrice\" IS NULL))");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Code).HasMaxLength(QuoteLimits.CodeMaxLength);
        b.Property(x => x.Name).HasMaxLength(QuoteLimits.NameMaxLength);
        b.Property(x => x.Subtitle).HasMaxLength(QuoteLimits.NameMaxLength);
        b.Property(x => x.Description).HasMaxLength(QuoteLimits.TextMaxLength);
        b.Property(x => x.SiteUrl).HasMaxLength(QuoteLimits.UrlMaxLength);
        b.Property(x => x.PhotoUrl).HasMaxLength(QuoteLimits.UrlMaxLength);
        b.Property(x => x.Season).HasMaxLength(QuoteLimits.CodeMaxLength);
        b.Property(x => x.SupplierUrl).HasMaxLength(QuoteLimits.UrlMaxLength);
        b.Property(x => x.SupplierName).HasMaxLength(QuoteLimits.NameMaxLength);
        b.Property(x => x.DecorationKind).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.DecorationUnitPrice).HasPrecision(12, 2);
        b.Property(x => x.IncludedEmbroideryPrice).HasPrecision(12, 2);
        b.Property(x => x.IncludedPrintPrice).HasPrecision(12, 2);
        b.Ignore(x => x.Decoration);
        b.Ignore(x => x.Included);
        b.Ignore(x => x.ShowsPositivePrice);

        b.HasIndex(x => new { x.QuoteId, x.Position });
        b.HasIndex(x => x.ProductId);
        b.HasIndex(x => x.EmbroideryCalculationId);

        b.HasMany(x => x.Options).WithOne().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Options).HasField("_options").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
