using ManagerPayroll.Domain.Months;
using ManagerPayroll.Domain.Months.Payouts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ManagerPayroll.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>manager_payroll.Payouts</c>: a paid salary as it was counted; at most one per manager of a month.</summary>
public sealed class SalaryPayoutConfiguration : IEntityTypeConfiguration<SalaryPayout>
{
    public void Configure(EntityTypeBuilder<SalaryPayout> builder)
    {
        builder.ToTable("Payouts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property<ManagerSalaryId>("SalaryId");
        builder.Property(x => x.ManagerName).HasMaxLength(256).IsRequired();
        builder.Property(x => x.CommissionPercent).HasPrecision(5, 2);
        builder.Property(x => x.FixedAmount).HasPrecision(18, 2);
        builder.Property(x => x.SalesTotal).HasPrecision(18, 2);
        builder.Property(x => x.RetroBonusTotal).HasPrecision(18, 2);
        builder.Property(x => x.Commission).HasPrecision(18, 2);
        builder.Property(x => x.FixedPart).HasPrecision(18, 2);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.PaidBy).HasMaxLength(256).IsRequired();
        builder.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();
        // Idempotency rules 2: one request makes one payout.
        builder.HasIndex(x => x.RequestId).IsUnique();
        builder.HasMany(x => x.Deals).WithOne().HasForeignKey("PayoutId").IsRequired().OnDelete(DeleteBehavior.Cascade);
    }
}
