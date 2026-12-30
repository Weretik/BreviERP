namespace Crm.Application.Abstractions.Customers.Leads;

/// <summary>Why a card may be the lead's company, the surest first (LEAD-003 R-02).</summary>
public enum LeadClientReason
{
    Lead,
    KeepinCrm,
    TaxCode,
    Phone,
    Email,
    Name,
}

public sealed record LeadClientMatch(Guid PublicId, string Name, string? TaxCode, string? ResponsibleName, bool Active,
    IReadOnlyList<LeadClientReason> Reasons)
{
    /// <summary>Surely the same company: a second card is never made (R-04).</summary>
    public bool IsSame => Reasons.Any(x => x is LeadClientReason.KeepinCrm or LeadClientReason.TaxCode);

    /// <summary>The card already took this lead in an attempt that did not finish.</summary>
    public bool HasLead => Reasons.Contains(LeadClientReason.Lead);
}
