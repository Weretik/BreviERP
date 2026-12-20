using Accounting.Domain.Receivables;
using Accounting.Infrastructure.Persistence;

namespace Accounting.Infrastructure.Persistence.Configurations.Receivables;

internal sealed class CustomerOpeningBalanceConfiguration : IEntityTypeConfiguration<CustomerOpeningBalance>
{
    public void Configure(EntityTypeBuilder<CustomerOpeningBalance> builder)
    {
        builder.ToTable("CustomerOpeningBalances");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasConversion(AccountingConverters.OpeningBalanceId).ValueGeneratedNever();
        builder.Property(x => x.Comment).HasMaxLength(CustomerOpeningBalance.CommentMaxLength);
        builder.Property(x => x.EnteredBy).HasMaxLength(CustomerOpeningBalance.ByMaxLength).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        // One balance per client: also the race guard of two first entries (REC-001 R-06).
        builder.HasIndex(x => x.CustomerPublicId).IsUnique();
    }
}
