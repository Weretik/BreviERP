using BuildingBlocks.Domain.Events;

namespace Correspondence.Domain.Letters.Events;

/// <summary>
/// A person attached a letter to a card or took it back (MAIL-001 R-09). Hiding advertising is not journalled.
/// </summary>
public sealed record LetterMoved(LetterId LetterId, LetterMove Kind, string Subject, string? CardName) : IDomainEvent;
