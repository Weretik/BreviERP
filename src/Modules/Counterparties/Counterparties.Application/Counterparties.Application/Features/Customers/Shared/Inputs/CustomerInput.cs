using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Shared.Inputs;

public sealed record CustomerInput(string Kind, string DisplayName, string? LegalName, string? TaxIdentity, IReadOnlyList<ExternalIdentityInput> ExternalIdentities);
