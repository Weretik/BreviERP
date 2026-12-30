namespace Counterparties.Contracts.Customers.Leads;

/// <summary>What is known about a lead when its client card is looked for.</summary>
public sealed record LeadCustomerQuery(
    long LeadId,
    long? KeepinClientId,
    string Company,
    string? TaxCode,
    IReadOnlyList<string> Phones,
    IReadOnlyList<string> Emails);
