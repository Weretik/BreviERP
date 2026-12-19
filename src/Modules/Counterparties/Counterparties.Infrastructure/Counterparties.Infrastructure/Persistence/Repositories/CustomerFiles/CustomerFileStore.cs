using Ardalis.Result;
using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace Counterparties.Infrastructure.Persistence.Repositories.CustomerFiles;

/// <summary>
/// Files change under a row lock of their client (<c>FOR UPDATE</c>), the race guard of the 500-file limit and of a double
/// delete (CP-003). Only the client row and its not deleted files are loaded, not the whole card.
/// </summary>
public sealed class CustomerFileStore(CounterpartiesDbContext db) : ICustomerFileStore
{
    public Task<bool> ExistsAsync(Guid customerPublicId, CancellationToken cancellationToken) =>
        db.Customers.AsNoTracking().AnyAsync(x => x.PublicId == customerPublicId && x.MergedIntoId == null, cancellationToken);

    public async Task<Result<T>> ChangeAsync<T>(Guid customerPublicId, Func<Customer, Result<T>> change,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var customer = (await db.Customers
                .FromSqlInterpolated($"SELECT * FROM counterparties.\"Customers\" WHERE \"PublicId\" = {customerPublicId} FOR UPDATE")
                .ToListAsync(cancellationToken)).SingleOrDefault();
            if (customer is null || customer.MergedIntoId is not null) return Result.NotFound();
            await db.Entry(customer).Collection(x => x.Files).Query().Where(x => x.DeletedAt == null).LoadAsync(cancellationToken);

            var result = change(customer);
            if (!result.IsSuccess) return result;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
