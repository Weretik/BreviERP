using Deals.Domain.Stages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deals.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>deals.DealStages</c>, «Етапи угод» (DEAL-003 «Data»).</summary>
public sealed class DealStageConfiguration : IEntityTypeConfiguration<DealStage>
{
    public void Configure(EntityTypeBuilder<DealStage> builder)
    {
        builder.ToTable("DealStages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(DealStage.NameMaxLength).IsRequired();
        // Race guard of «Етапи угод»: two saves at once cannot write one name twice.
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.Position);
    }
}
