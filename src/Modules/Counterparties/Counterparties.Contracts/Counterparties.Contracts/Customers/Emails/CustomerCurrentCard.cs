namespace Counterparties.Contracts.Customers.Emails;

/// <summary>The not merged client a saved public id means now.</summary>
public sealed record CustomerCurrentCard(Guid PublicId, string Name, bool Active);
