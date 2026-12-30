namespace Correspondence.Application.Abstractions.Cards;

/// <summary>Who opens a card: an administrator every client, others the clients they own (MAIL-001 R-07).</summary>
public sealed record CardReader(int UserId, bool IsAdmin);
