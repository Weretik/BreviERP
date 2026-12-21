namespace Counterparties.Contracts.Customers.LegalEntities;

/// <param name="CustomerId">The internal id of the client, for a module that stores that one.</param>
public sealed record CustomerLegalEntityInfo(Guid Id, long CustomerId, Guid CustomerPublicId, string Name, string? TaxCode);
