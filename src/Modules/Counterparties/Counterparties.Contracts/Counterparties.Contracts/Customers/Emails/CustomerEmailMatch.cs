namespace Counterparties.Contracts.Customers.Emails;

/// <summary>A client that has an e-mail; <paramref name="Email"/> is lower case.</summary>
public sealed record CustomerEmailMatch(string Email, Guid PublicId, string Name, bool Active);
