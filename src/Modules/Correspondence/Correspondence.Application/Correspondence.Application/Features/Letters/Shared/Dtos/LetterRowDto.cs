namespace Correspondence.Application.Features.Letters.Shared.Dtos;

/// <summary>A letter in a list.</summary>
/// <param name="Direction">«incoming» or «outgoing».</param>
/// <param name="Correspondents">The other side: the sender of an incoming letter, the recipients of an outgoing one.</param>
/// <param name="Managers">Whose mailboxes have the letter.</param>
/// <param name="HasFiles">It has attachments besides the pictures inside the text.</param>
/// <param name="Attached">A person put it into this card.</param>
public sealed record LetterRowDto(
    Guid Id,
    DateTimeOffset SentAt,
    string Direction,
    string Subject,
    string Snippet,
    IReadOnlyList<LetterPersonDto> Correspondents,
    IReadOnlyList<string> Managers,
    bool HasFiles,
    bool Attached);

public sealed record LetterPersonDto(string Address, string? Name);
