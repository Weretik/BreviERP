namespace Counterparties.Contracts.Customers.LegalEntities;

/// <summary>The client and its legal entity a tax code belongs to.</summary>
public sealed record CustomerTaxCodeMatch(Guid CustomerPublicId, string CustomerName, bool Active, Guid LegalEntityId,
    string LegalEntityName, string TaxCode);
