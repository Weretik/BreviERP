namespace Accounting.Application.Abstractions;

/// <summary>
/// «Клієнти» of the Crm module for operations; implemented in the host. «Бухгалтерія» is open to the director only, so
/// every client is visible here regardless of its manager.
/// </summary>
public interface IAccountingCustomerReader
{
    /// <summary>Clients whose name, ЄДРПОУ or contact matches <paramref name="search"/>; merged ones never come.</summary>
    Task<AccountingPartyPage> SearchAsync(string? search, bool activeOnly, int page, int pageSize,
        CancellationToken cancellationToken);

    /// <summary>The clients with these ids, archived too, so an old link still shows its name.</summary>
    Task<IReadOnlyList<AccountingParty>> FindAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>
    /// The id of this client and of every client merged into it, so the card shows the operations of all of them
    /// (CP-004 R-06); only the id itself when there is no such client.
    /// </summary>
    Task<IReadOnlyList<Guid>> FindCardIdsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// The clients linked to these KeepinCRM client ids (archived too), with the KeepinCRM id in
    /// <see cref="AccountingParty.ExternalId"/>; used when the old finance archive is moved over (stage 5).
    /// </summary>
    Task<IReadOnlyList<AccountingParty>> FindByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Active clients with a legal entity whose ЄДРПОУ/ІПН is one of <paramref name="taxIds"/>, with that code and entity;
    /// the statement import (stage 6) recognises a payer by it. A code of two clients comes twice (CP-004 R-04).
    /// </summary>
    Task<IReadOnlyList<AccountingParty>> FindByTaxIdsAsync(IReadOnlyCollection<string> taxIds,
        CancellationToken cancellationToken);

    /// <summary>The legal entity of this client; null when the client has no such entity (CP-004 R-05).</summary>
    Task<AccountingLegalEntity?> FindLegalEntityAsync(Guid customerId, Guid legalEntityId,
        CancellationToken cancellationToken);
}

/// <summary>«Постачальники» of the Reference module for operations; implemented in the host.</summary>
public interface IAccountingSupplierReader
{
    /// <summary>All suppliers, inactive too (the list is short).</summary>
    Task<IReadOnlyList<AccountingParty>> ListAsync(CancellationToken cancellationToken);
}

/// <summary>
/// A client or supplier as «Бухгалтерія» shows it; <c>Id</c> is its id as text, <c>TaxId</c> its ЄДРПОУ/ІПН and
/// <c>ExternalId</c> its KeepinCRM id when known. <c>LegalEntity</c> comes only with a search by tax code.
/// </summary>
public sealed record AccountingParty(string Id, string Name, string TaxId, bool Active, string? ExternalId = null,
    AccountingLegalEntity? LegalEntity = null);

/// <summary>A legal entity of a client card with its current name and code (CP-004).</summary>
public sealed record AccountingLegalEntity(Guid Id, string Name, string? TaxCode);

public sealed record AccountingPartyPage(IReadOnlyList<AccountingParty> Items, int Total);
