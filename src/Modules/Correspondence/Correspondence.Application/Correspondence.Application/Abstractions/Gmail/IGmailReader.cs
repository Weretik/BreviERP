namespace Correspondence.Application.Abstractions.Gmail;

/// <summary>A file of a letter.</summary>
public sealed record GmailFile(string FileName, byte[] Content);

/// <summary>Reads a mailbox through the Gmail API (MAIL-001 R-12, R-14, R-15). Never changes anything in it.</summary>
public interface IGmailReader
{
    /// <summary>A short-lived access token for the saved consent.</summary>
    Task<GmailRead<string>> OpenAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>The ids of the letters received or sent in the period; no drafts, chats, spam or trash.</summary>
    Task<GmailRead<IReadOnlyList<string>>> ListIdsAsync(string accessToken, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken);

    Task<GmailRead<LetterFacts>> GetLetterAsync(string accessToken, string gmailId, CancellationToken cancellationToken);

    Task<GmailRead<GmailFile>> GetFileAsync(string accessToken, string gmailId, string partId,
        CancellationToken cancellationToken);
}
