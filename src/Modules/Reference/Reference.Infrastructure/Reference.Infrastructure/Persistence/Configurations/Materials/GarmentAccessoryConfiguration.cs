using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Reference.Domain.GarmentAccessories;
using Reference.Domain.GarmentPartOperations;
using Reference.Infrastructure.Persistence;


namespace Reference.Infrastructure.Persistence.Configurations.Materials;

public sealed class GarmentAccessoryConfiguration : IEntityTypeConfiguration<GarmentAccessory>
{
    public void Configure(EntityTypeBuilder<GarmentAccessory> builder)
    {
        builder.ToTable("GarmentAccessoriesReference");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.HasIndex(x => x.Name);
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("\"Code\" IS NOT NULL");

        builder.Property(x => x.Code).HasMaxLength(GarmentAccessory.CodeMaxLength);

        builder.Property(x => x.Name)
            .HasMaxLength(GarmentAccessory.NameMaxLength)
            .IsRequired();

        builder.Property(x => x.Unit)
            .HasMaxLength(20)
            .HasDefaultValue(GarmentAccessory.DefaultUnit)
            .IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Comment).HasMaxLength(GarmentAccessory.CommentMaxLength);
        builder.Property(x => x.PriceUpdatedAt);

        builder.Property(x => x.Price)
            .HasConversion(ReferenceConverters.MoneyAmountConvert)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.SupplierId)
            .HasDefaultValueSql("1")
            .IsRequired();

        // The supplier lives in «Контрагенти» (another schema), so there is no foreign key, only the index (CP-001 R-04).
        builder.HasIndex(x => x.SupplierId);
    }
}
