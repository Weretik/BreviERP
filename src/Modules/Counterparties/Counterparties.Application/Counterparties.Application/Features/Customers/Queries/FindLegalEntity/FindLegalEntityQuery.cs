using BuildingBlocks.Domain.Identifiers.People;

namespace Counterparties.Application.Features.Customers.Queries.FindLegalEntity;

/// <summary>A legal entity with its client, for a module that keeps it on a document (CP-004 R-05); null when there is none.</summary>
public sealed record FindLegalEntityQuery(CustomerLegalEntityId Id) : IQuery<LegalEntityRow?>;

public sealed record LegalEntityRow(Guid Id, long CustomerId, Guid CustomerPublicId, string Name, string? TaxCode);
