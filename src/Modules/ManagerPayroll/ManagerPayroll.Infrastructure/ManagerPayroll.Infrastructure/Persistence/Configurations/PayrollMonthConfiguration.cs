using ManagerPayroll.Domain.Months;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ManagerPayroll.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>manager_payroll.Months</c>.</summary>
public sealed class PayrollMonthConfiguration : IEntityTypeConfiguration<PayrollMonth>
{
    public void Configure(EntityTypeBuilder<PayrollMonth> builder)
    {
        builder.ToTable("Months");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Version).IsConcurrencyToken();
        // One row per month: of two first changes at once one fails (R-06).
        builder.HasIndex(x => x.Period).IsUnique();
        builder.HasMany(x => x.Salaries).WithOne().HasForeignKey("MonthId").IsRequired().OnDelete(DeleteBehavior.Cascade);
    }
}
