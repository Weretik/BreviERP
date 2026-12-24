namespace Counterparties.Contracts.Customers;

/// <summary>A client of «Контрагенти › Клієнти»; <paramref name="KeepinId"/> is set only when asked by KeepinCRM id.</summary>
public sealed record CustomerInfo(Guid PublicId, string DisplayName, string? TaxIdentity, bool Active,
    string? KeepinId = null);

public sealed record CustomerPage(IReadOnlyList<CustomerInfo> Items, int Total);

/// <summary>An active, not merged client with the internal id a module stores beside the public one.</summary>
public sealed record CustomerRef(long Id, Guid PublicId, string DisplayName);

/// <summary>Clients of «Контрагенти › Клієнти» for other modules; every client, without the manager's access rule.</summary>
public interface ICustomerDirectory
{
    /// <summary>A page of clients by name or ЄДРПОУ, or the clients with <paramref name="ids"/>.</summary>
    Task<CustomerPage> SearchAsync(string? search, IReadOnlyCollection<Guid>? ids, bool activeOnly, int page,
        int pageSize, CancellationToken cancellationToken);

    Task<IReadOnlyList<CustomerInfo>> FindByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// The internal id of a client by its public id, for a module that stores the internal one (CARD-001 R-04);
    /// null when there is no such client.
    /// </summary>
    Task<long?> FindInternalIdAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>
    /// The phone numbers (digits only) of every contact of the client, for finding its calls (TEL-001 D2); null when
    /// there is no such client.
    /// </summary>
    Task<IReadOnlyList<string>?> FindPhoneNumbersAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>The active, not merged client with this public id (a КП, task or embroidery picks it); null otherwise.</summary>
    Task<CustomerRef?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>Active, not merged clients by KeepinCRM client id, for the import of old КП.</summary>
    Task<IReadOnlyDictionary<string, CustomerRef>> FindActiveByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// The one active client each name means, for a record of another module that has only the name (CARD-001). A name
    /// that no card or more than one card has is left out.
    /// </summary>
    Task<IReadOnlyDictionary<string, CustomerRef>> FindActiveByNamesAsync(IReadOnlyCollection<string> names,
        CancellationToken cancellationToken);

    /// <summary>
    /// What other modules may have stored for a client card: the client and every client merged into it, by internal
    /// id, public id and trimmed name (CARD-001 R-04), with its legal entities and alternative names that no other card
    /// has (CP-004 R-04). Null when there is no such card.
    /// </summary>
    Task<CustomerLinkKeys?> FindLinkKeysAsync(Guid publicId, CancellationToken cancellationToken);
}

/// <param name="InternalIds">The client first, then the clients merged into it.</param>
/// <param name="Names">Trimmed names (as written), to find a record moved from an old system with a name only.</param>
public sealed record CustomerLinkKeys(
    IReadOnlyList<long> InternalIds,
    IReadOnlyList<Guid> PublicIds,
    IReadOnlyList<string> Names);
