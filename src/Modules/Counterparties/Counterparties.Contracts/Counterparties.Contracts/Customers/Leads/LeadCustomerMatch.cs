namespace Counterparties.Contracts.Customers.Leads;

/// <summary>Why a card may be the lead's company, the surest reason first.</summary>
public enum LeadMatchReason
{
    /// <summary>The card already took this lead.</summary>
    Lead,

    /// <summary>The same KeepinCRM client.</summary>
    KeepinCrm,

    /// <summary>A legal entity with the same ЄДРПОУ/ІПН.</summary>
    TaxCode,
    Phone,
    Email,

    /// <summary>The same company name, whatever its case, quotes and legal form.</summary>
    Name,
}

/// <param name="Active">False for a card marked not used; a lead cannot be given to it.</param>
public sealed record LeadCustomerMatch(
    Guid PublicId,
    string DisplayName,
    string? TaxCode,
    string? ResponsibleName,
    bool Active,
    IReadOnlyList<LeadMatchReason> Reasons);
