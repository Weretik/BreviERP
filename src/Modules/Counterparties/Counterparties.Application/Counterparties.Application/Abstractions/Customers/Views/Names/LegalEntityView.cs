namespace Counterparties.Application.Abstractions.Customers.Views.Names;

/// <summary>A legal entity of a client card (CP-004 R-01); the primary one repeats in the card's own fields.</summary>
public sealed record LegalEntityView(Guid Id, string Name, string? TaxCode, string? Iban, string? Address, bool IsPrimary);
