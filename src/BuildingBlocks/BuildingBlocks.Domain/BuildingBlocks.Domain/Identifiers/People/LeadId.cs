namespace BuildingBlocks.Domain.Identifiers.People;

/// <summary>
/// A company to call of «Ліди». Crm owns the lead; Correspondence keeps it on a letter attached by hand (MAIL-001).
/// Shared kernel (ADR-0020).
/// </summary>
public readonly record struct LeadId(long Value);
