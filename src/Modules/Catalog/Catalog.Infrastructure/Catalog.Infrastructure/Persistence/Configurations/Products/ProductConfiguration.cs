using BuildingBlocks.Domain.Identifiers.Products;
using BuildingBlocks.Infrastructure.Database;
using Catalog.Domain.Products;
using Catalog.Domain.Products.ValueObjects;


namespace Catalog.Infrastructure.Persistence.Configurations.Products;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", "catalog");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new ProductId(x))
            .ValueGeneratedNever();

        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.RuName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Slug)
            .HasConversion(x => x.Value, x => ProductSlug.Create(x).Value)
            .HasMaxLength(160)
            .IsRequired();

        builder.Property(x => x.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.ModelCode).HasMaxLength(80);
        builder.Property(x => x.CompositionVersion).HasDefaultValue(0L).IsConcurrencyToken();
        builder.HasIndex(x => x.ModelCode).IsUnique();
        // A Media library document (CAT-020); no foreign key between schemas, like product photos.
        builder.Property(x => x.PassportMediaFileId).HasConversion(x => x!.Value.Value, x => new MediaFileId(x));
        builder.HasIndex(x => x.PassportMediaFileId).HasFilter("\"PassportMediaFileId\" IS NOT NULL");
        builder.HasSearchText(nameof(Product.Name), nameof(Product.RuName));

        builder.Property(x => x.DescriptionUk).HasMaxLength(20_000).IsRequired();
        builder.Property(x => x.DescriptionRu).HasMaxLength(20_000).IsRequired();
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.IsDeleted).HasDefaultValue(false).IsRequired();
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.RuName).IsUnique();
        builder.HasIndex(x => x.Slug).IsUnique();

        builder.HasOne(x => x.SewingDetails)
            .WithOne()
            .HasForeignKey<SewingProductDetails>(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PpeDetails)
            .WithOne()
            .HasForeignKey<PpeProductDetails>(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Photos)
            .WithOne()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Categories)
            .WithOne()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.InformationBlocks)
            .WithOne()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.CharacteristicTables)
            .WithOne()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Articles).HasField("_articles").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.MaterialLines).HasField("_materialLines").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.OperationLines).HasField("_operationLines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
