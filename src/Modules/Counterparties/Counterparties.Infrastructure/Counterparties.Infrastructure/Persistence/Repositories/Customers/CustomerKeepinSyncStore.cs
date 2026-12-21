using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.EntityFrameworkCore;
using Counterparties.Contracts.Customers;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Infrastructure.Persistence;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;


namespace Counterparties.Infrastructure.Persistence.Repositories.Customers;

internal sealed class CustomerKeepinSyncStore(CounterpartiesDbContext db, IEnumerable<ICustomerUsageSource> usages)
    : ICustomerKeepinSyncStore
{
    public async Task<IReadOnlyList<Customer>> ListWithDetailsAsync(CancellationToken cancellationToken) =>
        await db.Customers
            .Where(x => x.MergedIntoId == null)
            .Include(x => x.Contacts).ThenInclude(x => x.Channels)
            .Include(x => x.ExternalIdentities)
            .Include(x => x.Notes)
            .Include(x => x.LegalEntities)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<CustomerId>> ListInUseAsync(CancellationToken cancellationToken)
    {
        // Clients other modules refer to (КП in Crm) through the port they implement (ADR-0019).
        var used = new List<CustomerId>();
        foreach (var usage in usages)
            used.AddRange((await usage.ListUsedCustomerIdsAsync(cancellationToken)).Select(x => new CustomerId(x)));
        var mergeTargets = await db.Customers.Where(x => x.MergedIntoId != null).Select(x => x.MergedIntoId!.Value).ToListAsync(cancellationToken);
        return used.Concat(mergeTargets).ToHashSet();
    }

    public void Add(Customer customer) => db.Customers.Add(customer);

    /// <summary>
    /// Contacts and identities use restrict delete, so they go first; channels cascade with contacts, notes, history
    /// lines, legal entities and alternative names with the client.
    /// </summary>
    public void Remove(Customer customer)
    {
        db.Set<CustomerChannel>().RemoveRange(customer.Contacts.SelectMany(x => x.Channels));
        db.Contacts.RemoveRange(customer.Contacts);
        db.Set<Counterparties.Domain.Customers.ExternalIdentities.CustomerExternalIdentity>().RemoveRange(customer.ExternalIdentities);
        db.Customers.Remove(customer);
    }

    public async Task SaveAsync(DateTimeOffset syncedAt, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.ChangeTracker.DetectChanges();
        // Release an old unique primary slot before EF orders inserts and updates, as CustomerWriteSession does.
        foreach (var entry in db.ChangeTracker.Entries<CustomerContact>().Where(x => x.State == EntityState.Modified))
        {
            if (entry.Property(x => x.IsPrimary).OriginalValue && !entry.Entity.IsPrimary)
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE counterparties.\"CustomerContacts\" SET \"IsPrimary\" = false WHERE \"Id\" = {entry.Entity.Id.Value}",
                    cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await db.Customers
            .Where(x => x.MergedIntoId == null && x.ExternalIdentities.Any(i =>
                i.Source == KeepinCrmClientIdentity.Source && i.Type == KeepinCrmClientIdentity.Type))
            .ExecuteUpdateAsync(x => x.SetProperty(c => c.KeepinSyncedAt, syncedAt), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
