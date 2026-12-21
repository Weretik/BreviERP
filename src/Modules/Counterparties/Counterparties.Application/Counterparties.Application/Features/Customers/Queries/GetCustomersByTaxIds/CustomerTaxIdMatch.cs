namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByTaxIds;

/// <summary>The client and the legal entity whose code was asked for (CP-004 R-04).</summary>
public sealed record CustomerTaxIdMatch(Guid PublicId, string DisplayName, bool Active, Guid LegalEntityId,
    string LegalEntityName, string TaxCode);
