using BuildingBlocks.Domain.Identifiers.People;

namespace Shipping.Application.Abstractions.Customers;

/// <summary>A legal entity of a client card with its current name and code (CP-004).</summary>
public sealed record ShippingLegalEntity(CustomerLegalEntityId Id, string Name, string? TaxCode);
