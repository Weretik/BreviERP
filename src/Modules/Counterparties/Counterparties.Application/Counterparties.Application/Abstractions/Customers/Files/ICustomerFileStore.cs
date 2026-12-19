using Counterparties.Domain.Customers;

namespace Counterparties.Application.Abstractions.Customers.Files;

/// <summary>The write side of client files (CP-003).</summary>
public interface ICustomerFileStore
{
    /// <summary>True when the client exists and was not merged into another one.</summary>
    Task<bool> ExistsAsync(Guid customerPublicId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the client row, loads its files that are not deleted, runs <paramref name="change"/> on the root and saves it
    /// in one transaction when it succeeds. NotFound when the client does not exist or was merged.
    /// </summary>
    Task<Result<T>> ChangeAsync<T>(Guid customerPublicId, Func<Customer, Result<T>> change,
        CancellationToken cancellationToken);
}
