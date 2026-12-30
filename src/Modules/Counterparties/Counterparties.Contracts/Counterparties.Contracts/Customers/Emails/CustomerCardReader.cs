namespace Counterparties.Contracts.Customers.Emails;

/// <summary>Who opens a client card: an administrator every card, others the clients they own.</summary>
public sealed record CustomerCardReader(int UserId, bool IsAdmin);
