namespace Deals.Application.Abstractions;

/// <summary>Persistence port of «Угоди»; implemented by DealsDbContext. Lines are reached only through their deal.</summary>
public interface IDealsDbContext
{
    DbSet<Deal> Deals { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
