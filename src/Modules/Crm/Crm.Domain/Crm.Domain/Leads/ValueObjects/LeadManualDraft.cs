namespace Crm.Domain.Leads.ValueObjects;

/// <summary>What «Додати лід» asks for (LEAD-001 R-15); <see cref="Lead.CreateManual"/> checks it.</summary>
public readonly record struct LeadManualDraft(
    string? Company,
    string? Phone,
    string? Email,
    string? Region,
    string? Industry,
    string? WhomToCall,
    string? Comment);
