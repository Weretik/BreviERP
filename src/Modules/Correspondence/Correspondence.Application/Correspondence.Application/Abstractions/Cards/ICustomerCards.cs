namespace Correspondence.Application.Abstractions.Cards;

/// <summary>Clients of «Контрагенти» for letters (MAIL-001 R-04); adapter over Counterparties.</summary>
public interface ICustomerCards
{
    /// <summary>Null when there is no such card or the reader may not open it.</summary>
    Task<CustomerCard?> FindAsync(Guid publicId, CardReader reader, CancellationToken cancellationToken);

    /// <summary>Null when there is no such active client; no access rule, as every pick of a client.</summary>
    Task<AttachableCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken);

    Task<IReadOnlyList<CustomerByEmail>> FindByEmailsAsync(IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken);

    /// <summary>What saved public ids mean now, after merges.</summary>
    Task<IReadOnlyDictionary<Guid, CustomerName>> FindCurrentAsync(IReadOnlyCollection<Guid> publicIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<string, CustomerName>> FindByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken);
}
