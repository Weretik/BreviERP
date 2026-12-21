using Counterparties.Domain.Customers;

namespace Counterparties.Application.Abstractions.Customers;

public interface ICustomerWriteSession
{
    Task<Customer?> LoadAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>
    /// The name of another client that already has <paramref name="taxCode"/> (CP-004 R-03); null when it is free. Holds
    /// the code for this transaction, so two cards cannot take it at once.
    /// </summary>
    Task<string?> FindTaxCodeHolderAsync(string taxCode, Guid exceptPublicId, CancellationToken cancellationToken);

    void Add(Customer customer);
    Task FlushAsync(CancellationToken cancellationToken);
}
