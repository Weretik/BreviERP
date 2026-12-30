namespace Correspondence.Domain.Mailboxes.Reading;

/// <summary>A period of a mailbox whose letters are read together: from <see cref="From"/> up to <see cref="To"/>.</summary>
public readonly record struct ReadWindow(DateTimeOffset From, DateTimeOffset To, ReadWindowKind Kind);
