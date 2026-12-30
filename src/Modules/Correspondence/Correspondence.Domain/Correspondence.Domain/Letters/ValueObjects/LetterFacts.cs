using Correspondence.Domain.Letters.Enums;

namespace Correspondence.Domain.Letters.ValueObjects;

/// <summary>What a mailbox says about one letter, before the rules of <see cref="Letter"/> are checked (MAIL-001 R-01).</summary>
/// <param name="GmailId">The id of this copy in its mailbox.</param>
/// <param name="IsSent">Gmail marks this copy as sent by the mailbox.</param>
public sealed record LetterFacts(
    string GmailId,
    string? MessageId,
    DateTimeOffset SentAt,
    bool IsSent,
    string? Subject,
    string? Snippet,
    string? Body,
    IReadOnlyList<ParticipantFacts> Participants,
    IReadOnlyList<AttachmentFacts> Attachments);

public readonly record struct ParticipantFacts(ParticipantRole Role, string Address, string? Name);

/// <param name="PartId">The MIME part number in Gmail; stable, unlike Gmail's attachment id.</param>
/// <param name="IsInline">A picture inside the text, such as a logo of the signature.</param>
public readonly record struct AttachmentFacts(string PartId, string? FileName, string? ContentType, long Size, bool IsInline);
