using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Application.Outbox;
using Microsoft.EntityFrameworkCore;
using Shipping.Application.Abstractions;
using Shipping.Domain.Addresses;
using Shipping.Domain.Shipments;
using Shipping.Domain.Sync;

namespace Shipping.Infrastructure.Persistence;

/// <summary>The <c>shipping</c> schema: address books, shipments, the status task row and the outbox (SHP-001 «Data»).</summary>
public sealed class ShippingDbContext(DbContextOptions<ShippingDbContext> options) : DbContext(options), IShippingDbContext
{
    public const string Schema = "shipping";

    public DbSet<AddressBook> AddressBooks => Set<AddressBook>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<TrackingSync> TrackingSyncs => Set<TrackingSync>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddTypedIds(typeof(AddressBook).Assembly);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(Schema);
        builder.AddOutbox();
        builder.ApplyConfigurationsFromAssembly(typeof(ShippingDbContext).Assembly);
    }
}
