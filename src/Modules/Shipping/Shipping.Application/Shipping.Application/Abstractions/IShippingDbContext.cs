namespace Shipping.Application.Abstractions;

/// <summary>Persistence port of «Відправки» (SHP-001); implemented by ShippingDbContext. Queries read it without tracking.</summary>
public interface IShippingDbContext
{
    DbSet<AddressBook> AddressBooks { get; }
    DbSet<Shipment> Shipments { get; }
    DbSet<TrackingSync> TrackingSyncs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
