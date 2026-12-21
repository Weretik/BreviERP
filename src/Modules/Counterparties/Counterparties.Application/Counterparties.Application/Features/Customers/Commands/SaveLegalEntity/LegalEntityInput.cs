namespace Counterparties.Application.Features.Customers.Commands.SaveLegalEntity;

public sealed record LegalEntityInput(string Name, string? TaxCode, string? Iban, string? Address, bool IsPrimary);
