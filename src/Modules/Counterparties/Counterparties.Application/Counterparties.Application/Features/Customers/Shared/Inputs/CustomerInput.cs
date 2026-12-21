using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Shared.Inputs;

/// <param name="Profile">«Вид діяльності» and «Кількість працівників»; null keeps them as they are (CP-002 R-09).</param>
public sealed record CustomerInput(string Kind, string DisplayName, string? LegalName, string? TaxIdentity,
    IReadOnlyList<ExternalIdentityInput> ExternalIdentities, CustomerProfileInput? Profile = null);
