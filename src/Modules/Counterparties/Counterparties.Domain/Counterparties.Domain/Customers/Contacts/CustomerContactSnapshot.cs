namespace Counterparties.Domain.Customers.Contacts;

/// <summary>A contact's values as the card shows them, kept to tell what an edit changed (CP-002 R-06).</summary>
/// <param name="Phones">Phones in their order, joined with «, ».</param>
/// <param name="Emails">E-mails in their order, joined with «, ».</param>
public sealed record CustomerContactSnapshot(string Name, string? Position, string? Phones, string? Emails, bool Active,
    bool IsPrimary);
