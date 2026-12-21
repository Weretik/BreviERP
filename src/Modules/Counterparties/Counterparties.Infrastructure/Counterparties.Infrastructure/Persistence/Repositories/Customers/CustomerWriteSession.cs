using Counterparties.Infrastructure.Persistence;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Infrastructure.Persistence.Repositories.Customers;

internal sealed class CustomerWriteSession(CounterpartiesDbContext db) : ICustomerWriteSession
{
    public async Task<Customer?> LoadAsync(Guid publicId, CancellationToken cancellationToken)
    {
        var roots = await db.Customers.FromSqlInterpolated($"SELECT * FROM counterparties.\"Customers\" WHERE \"PublicId\" = {publicId} FOR UPDATE").ToListAsync(cancellationToken);
        var customer = roots.SingleOrDefault();
        if (customer is null) return null;
        await db.Entry(customer).Collection(x => x.Contacts).Query().Include(x => x.Channels).LoadAsync(cancellationToken);
        await db.Entry(customer).Collection(x => x.ExternalIdentities).LoadAsync(cancellationToken);
        // CP-002: a merge moves the notes too; the history is append-only and never loaded.
        await db.Entry(customer).Collection(x => x.Notes).LoadAsync(cancellationToken);
        // CP-003: a merge moves the files that are not deleted.
        await db.Entry(customer).Collection(x => x.Files).Query().Where(x => x.DeletedAt == null).LoadAsync(cancellationToken);
        // CP-004: the primary entity follows the card's own fields, and a merge moves the entities and names.
        await db.Entry(customer).Collection(x => x.LegalEntities).LoadAsync(cancellationToken);
        await db.Entry(customer).Collection(x => x.Aliases).LoadAsync(cancellationToken);
        return customer;
    }

    public async Task<string?> FindTaxCodeHolderAsync(string taxCode, Guid exceptPublicId, CancellationToken cancellationToken)
    {
        var key = BitConverter.ToInt64(SHA256.HashData(Encoding.UTF8.GetBytes($"counterparties:tax-code:{taxCode}")));
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
        return await db.Customers.AsNoTracking()
            .Where(x => x.MergedIntoId == null && x.PublicId != exceptPublicId && x.LegalEntities.Any(e => e.TaxCode == taxCode))
            .OrderBy(x => x.Id).Select(x => x.DisplayName).FirstOrDefaultAsync(cancellationToken);
    }

    public void Add(Customer customer) => db.Customers.Add(customer);

    public async Task FlushAsync(CancellationToken cancellationToken)
    {
        db.ChangeTracker.DetectChanges();
        // Release the old unique primary slot before EF orders inserts/updates.
        foreach (var entry in db.ChangeTracker.Entries<CustomerContact>().Where(x => x.State == EntityState.Modified))
        {
            if (entry.Property(x => x.IsPrimary).OriginalValue && !entry.Entity.IsPrimary)
                await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE counterparties.\"CustomerContacts\" SET \"IsPrimary\" = false WHERE \"Id\" = {entry.Entity.Id.Value}", cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
