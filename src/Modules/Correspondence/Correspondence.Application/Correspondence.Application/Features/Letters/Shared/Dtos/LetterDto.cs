namespace Correspondence.Application.Features.Letters.Shared.Dtos;

/// <summary>One letter opened.</summary>
/// <param name="Body">Plain text.</param>
/// <param name="CanReturn">It was attached by hand and is in a mailbox of the reader, who may take it back.</param>
public sealed record LetterDto(
    Guid Id,
    DateTimeOffset SentAt,
    string Direction,
    string Subject,
    string Body,
    IReadOnlyList<LetterPersonDto> From,
    IReadOnlyList<LetterPersonDto> To,
    IReadOnlyList<LetterPersonDto> Cc,
    IReadOnlyList<LetterPersonDto> Bcc,
    IReadOnlyList<LetterFileDto> Files,
    IReadOnlyList<string> Managers,
    bool CanReturn);

/// <param name="PartId">Names the file in the letter; used to open it.</param>
/// <param name="Inline">A picture inside the text, such as a signature logo.</param>
public sealed record LetterFileDto(string PartId, string FileName, string ContentType, long Size, bool Inline);
