using ManagerPayroll.Domain.Rates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ManagerPayroll.Infrastructure.Persistence.Configurations;

/// <summary>Table <c>manager_payroll.Rates</c>: the rates from a month on, one row per starting month.</summary>
public sealed class PayrollRateConfiguration : IEntityTypeConfiguration<PayrollRate>
{
    public void Configure(EntityTypeBuilder<PayrollRate> builder)
    {
        builder.ToTable("Rates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.From).HasColumnName("FromMonth");
        builder.ComplexProperty(x => x.Rates, b =>
        {
            b.Property(x => x.CommissionPercent).HasPrecision(5, 2).HasColumnName("CommissionPercent");
            b.Property(x => x.FixedAmount).HasPrecision(18, 2).HasColumnName("FixedAmount");
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => x.From).IsUnique();
    }
}
