using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Reference.Domain.GarmentAccessories;
using Reference.Domain.GarmentPartOperations;
using Reference.Infrastructure.Persistence;
using Reference.Domain.Fabrics;


namespace Reference.Infrastructure.Persistence.Configurations.Materials;

public sealed class FabricConfiguration : IEntityTypeConfiguration<Fabric>
{
    public void Configure(EntityTypeBuilder<Fabric> builder)
    {
        builder.ToTable("FabricsReference");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // The Calculator sheet has fabrics with the same name; the code is the unique key.
        builder.HasIndex(x => x.Name);
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("\"Code\" IS NOT NULL");

        builder.Property(x => x.Code).HasMaxLength(Fabric.CodeMaxLength);

        builder.Property(x => x.Name)
            .HasMaxLength(Fabric.NameMaxLength)
            .IsRequired();

        builder.Property(x => x.NameRu).HasMaxLength(Fabric.NameMaxLength);
        builder.Property(x => x.Composition).HasMaxLength(Fabric.CompositionMaxLength);
        builder.Property(x => x.CompositionRu).HasMaxLength(Fabric.CompositionMaxLength);
        builder.Property(x => x.Density).HasMaxLength(Fabric.DensityMaxLength);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Comment).HasMaxLength(Fabric.CommentMaxLength);
        builder.Property(x => x.ProposalDescription).HasMaxLength(Fabric.ProposalDescriptionMaxLength);
        builder.Property(x => x.PriceUpdatedAt);

        builder.Property(x => x.Price)
            .HasConversion(ReferenceConverters.MoneyAmountConvert)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.ProviderId)
            .IsRequired();

        // The supplier lives in «Контрагенти» (another schema), so there is no foreign key, only the index (CP-001 R-04).
        builder.HasIndex(x => x.ProviderId);
    }
}

