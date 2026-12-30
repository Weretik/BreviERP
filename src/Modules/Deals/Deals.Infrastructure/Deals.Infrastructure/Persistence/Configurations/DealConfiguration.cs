using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure.Database;
using Deals.Domain.Deals;
using Deals.Domain.Deals.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deals.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>deals.Deals</c> (DEAL-001 «Data», DEAL-003 «Data»).</summary>
public sealed class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    public void Configure(EntityTypeBuilder<Deal> builder)
    {
        builder.ToTable("Deals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Title).HasMaxLength(Deal.TitleMaxLength).IsRequired();
        builder.Property(x => x.CustomerName).HasMaxLength(Deal.NameMaxLength);
        builder.Property(x => x.LegalEntityName).HasMaxLength(DealLegalEntity.NameMaxLength);
        builder.Property(x => x.LegalEntityTaxCode).HasMaxLength(DealLegalEntity.TaxCodeMaxLength);
        builder.Property(x => x.ResponsibleName).HasMaxLength(Deal.NameMaxLength);
        builder.Property(x => x.FunnelName).HasMaxLength(Deal.NameMaxLength);
        builder.Property(x => x.StageName).HasMaxLength(Deal.NameMaxLength);
        builder.Property(x => x.Result).HasMaxLength(Deal.NameMaxLength);
        builder.ComplexProperty(x => x.Total, total =>
        {
            total.Property(x => x.Amount).HasColumnName("Total").HasPrecision(18, 2);
            total.Property(x => x.Currency).HasColumnName("Currency").HasMaxLength(3).IsRequired();
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.RequestHash).HasMaxLength(RequestKey.HashLength);
        builder.Property(x => x.RetroBonus).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Ignore(x => x.SalaryBase);
        // DEAL-003 D4: a deleted deal is hidden everywhere; the import and the request-id lookup read past the filter.
        builder.HasQueryFilter(x => x.DeletedAt == null);
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.DealId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Idempotency rules: a repeated import finds the deal by its agreement; a racing insert fails, never duplicates.
        builder.HasIndex(x => x.KeepinCrmAgreementId).IsUnique()
            .HasFilter("\"KeepinCrmAgreementId\" IS NOT NULL");
        // DEAL-002 R-02: «Нова угода» is saved once per requestId; a racing copy is refused here and answers the winner.
        builder.HasIndex(x => x.RequestId).IsUnique().HasFilter("\"RequestId\" IS NOT NULL");
        // Database rules 3: equality column first, then the sort of the list, then Id.
        builder.HasIndex(x => new { x.OpenedAt, x.Id }).IsDescending(true, true);
        builder.HasIndex(x => new { x.StageName, x.OpenedAt }).IsDescending(false, true);
        builder.HasIndex(x => new { x.CustomerPublicId, x.OpenedAt }).IsDescending(false, true);
        builder.HasIndex(x => x.ResponsibleUserId);
        // DEAL-004: the sales of a year read only prepaid deals.
        builder.HasIndex(x => x.OpenedAt).HasDatabaseName("IX_Deals_OpenedAt_Prepaid")
            .HasFilter("\"PrepaidOn\" IS NOT NULL");
        // Database rules 2.1: every word of the search on the trigram-indexed title, client and legal entity.
        builder.HasSearchText(nameof(Deal.Title), nameof(Deal.CustomerName), nameof(Deal.LegalEntityName),
            nameof(Deal.LegalEntityTaxCode));
    }
}
