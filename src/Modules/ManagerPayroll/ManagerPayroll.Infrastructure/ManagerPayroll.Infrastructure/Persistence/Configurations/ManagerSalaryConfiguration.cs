using ManagerPayroll.Domain.Months;
using ManagerPayroll.Domain.Months.Payouts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ManagerPayroll.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>manager_payroll.Salaries</c>: days worked, one row per manager of a month.</summary>
public sealed class ManagerSalaryConfiguration : IEntityTypeConfiguration<ManagerSalary>
{
    public void Configure(EntityTypeBuilder<ManagerSalary> builder)
    {
        builder.ToTable("Salaries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property<PayrollMonthId>("MonthId");
        builder.Ignore(x => x.IsPaid);
        builder.HasIndex("MonthId", nameof(ManagerSalary.UserId)).IsUnique();
        builder.HasOne(x => x.Payout).WithOne().HasForeignKey<SalaryPayout>("SalaryId").IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
