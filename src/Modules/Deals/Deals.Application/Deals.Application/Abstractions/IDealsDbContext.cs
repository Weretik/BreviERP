namespace Deals.Application.Abstractions;

/// <summary>Persistence port of «Угоди»; implemented by DealsDbContext. Lines are reached only through their deal.</summary>
public interface IDealsDbContext
{
    /// <summary>Deals that are not deleted (a query filter hides deleted ones; the import reads past it).</summary>
    DbSet<Deal> Deals { get; }

    /// <summary>«Етапи угод» (DEAL-003 D2).</summary>
    DbSet<DealStage> DealStages { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
