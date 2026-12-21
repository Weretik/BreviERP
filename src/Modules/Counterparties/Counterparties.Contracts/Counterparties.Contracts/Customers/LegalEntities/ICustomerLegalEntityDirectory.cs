namespace Counterparties.Contracts.Customers.LegalEntities;

/// <summary>Legal entities of clients for the modules that keep one on a document (CP-004 R-05).</summary>
public interface ICustomerLegalEntityDirectory
{
    /// <summary>The entity with its client; null when there is none. The caller checks that it is the document's client.</summary>
    Task<CustomerLegalEntityInfo?> FindAsync(Guid legalEntityId, CancellationToken cancellationToken);

    /// <summary>
    /// Active, not merged clients that have a legal entity with one of these ЄДРПОУ/ІПН codes. A code saved in two old
    /// cards comes back twice: the caller must let a person choose.
    /// </summary>
    Task<IReadOnlyList<CustomerTaxCodeMatch>> FindByTaxCodesAsync(IReadOnlyCollection<string> taxCodes,
        CancellationToken cancellationToken);
}
