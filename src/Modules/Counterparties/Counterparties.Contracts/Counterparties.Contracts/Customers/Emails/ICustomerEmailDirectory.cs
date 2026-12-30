namespace Counterparties.Contracts.Customers.Emails;

/// <summary>Clients by e-mail address, for a module that finds a client's letters (MAIL-001 R-04).</summary>
public interface ICustomerEmailDirectory
{
    /// <summary>
    /// The client card with the e-mails of all its contacts; null when there is no such card or
    /// <paramref name="reader"/> may not open it (the card's own access rule).
    /// </summary>
    Task<CustomerEmailCard?> FindCardAsync(Guid publicId, CustomerCardReader reader, CancellationToken cancellationToken);

    /// <summary>Every not merged client, active or not, that has one of <paramref name="emails"/>; letter case is ignored.</summary>
    Task<IReadOnlyList<CustomerEmailMatch>> FindByEmailsAsync(IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken);

    /// <summary>
    /// For each public id saved earlier, the card it is now: itself, or the client it was merged into. An unknown id is
    /// left out.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, CustomerCurrentCard>> FindCurrentCardsAsync(IReadOnlyCollection<Guid> publicIds,
        CancellationToken cancellationToken);
}
