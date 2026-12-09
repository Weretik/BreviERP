namespace Crm.Domain.Leads.ValueObjects;

/// <summary>
/// A KeepinCRM lead as Brevi reads it (LEAD-001 R-16): <see cref="Name"/> is the company, else the contact person;
/// <see cref="Person"/> is whom to call when there is a company; <see cref="Phones"/> are joined with commas.
/// </summary>
public readonly record struct LeadKeepinCard(
    long ClientId,
    string? Name,
    string? Person,
    string? Phones,
    string? Email,
    string? Region,
    string? Note);
