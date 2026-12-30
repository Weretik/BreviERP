using ManagerPayroll.Domain.Months.Payouts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ManagerPayroll.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>manager_payroll.PayoutDeals</c>: the deals of a payout as they were on the payday.</summary>
public sealed class PayoutDealConfiguration : IEntityTypeConfiguration<PayoutDeal>
{
    public void Configure(EntityTypeBuilder<PayoutDeal> builder)
    {
        builder.ToTable("PayoutDeals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property<SalaryPayoutId>("PayoutId");
        builder.Property(x => x.Title).IsRequired();
        builder.Property(x => x.Total).HasPrecision(18, 2);
        builder.Property(x => x.RetroBonus).HasPrecision(18, 2);
        builder.Property(x => x.Accrual).HasPrecision(18, 2);
        // A deal is paid once ever: moving it to another month or manager never pays it again (R-01).
        builder.HasIndex(x => x.DealId).IsUnique();
    }
}
