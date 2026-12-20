using Accounting.Domain.Receivables;
using Accounting.Infrastructure.Persistence;

namespace Accounting.Infrastructure.Persistence.Configurations.Receivables;

internal sealed class ReceivablesPolicyConfiguration : IEntityTypeConfiguration<ReceivablesPolicy>
{
    public void Configure(EntityTypeBuilder<ReceivablesPolicy> builder)
    {
        builder.ToTable("ReceivablesPolicies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(AccountingConverters.PolicyId).ValueGeneratedNever();
        builder.Property(x => x.ChangedBy).HasMaxLength(ReceivablesPolicy.ByMaxLength).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
