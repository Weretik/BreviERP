using Correspondence.Application.Abstractions.Gmail;

namespace Correspondence.Application.Features.Letters.Shared;

/// <summary>A file of a letter ready to download.</summary>
public sealed record LetterFile(string FileName, string ContentType, byte[] Content);

/// <summary>
/// Reads a file of a letter from Gmail at the moment it is opened (MAIL-001 R-15): from the copy its part numbers come
/// from, else from another copy that has the same file under the same number.
/// </summary>
public sealed class LetterFiles(ICorrespondenceDbContext db, IGmailReader gmail, IMailboxProtector protector)
{
    public async Task<Result<LetterFile>> OpenAsync(IQueryable<Letter> letters, LetterId id, string partId,
        CancellationToken cancellationToken)
    {
        var letter = await letters.Where(x => x.Id == id).AsSplitQuery()
            .Select(x => new
            {
                File = x.Attachments.Where(a => a.PartId == partId).Select(a => new { a.FileName, a.ContentType }).FirstOrDefault(),
                Copies = x.Copies.Select(c => new { c.MailboxId, c.GmailId, c.IsSource }).ToList()
            }).SingleOrDefaultAsync(cancellationToken);
        if (letter is null) return LetterErrors.NotFound.ToResult<LetterFile>();
        if (letter.File is null) return Result.NotFound(LetterMessages.FileNotFound);

        var mailboxIds = letter.Copies.Select(x => x.MailboxId).Distinct().ToList();
        var tokens = await db.Mailboxes.AsNoTracking()
            .Where(x => mailboxIds.Contains(x.Id) && x.ProtectedRefreshToken != null && !x.NeedsReconnect)
            .ToDictionaryAsync(x => x.Id, x => x.ProtectedRefreshToken!, cancellationToken);
        var last = new GmailRead<GmailFile>(GmailOutcome.AccessLost, null, LetterMessages.MailboxOff);
        foreach (var copy in letter.Copies.Where(x => tokens.ContainsKey(x.MailboxId)).OrderByDescending(x => x.IsSource))
        {
            last = await ReadAsync(tokens[copy.MailboxId], copy.GmailId, partId, cancellationToken);
            if (last.IsOk && (copy.IsSource || last.Value!.FileName == letter.File.FileName))
                return Result.Success(new LetterFile(letter.File.FileName, letter.File.ContentType, last.Value!.Content));
        }

        return last.Outcome is GmailOutcome.Missing or GmailOutcome.Unreadable or GmailOutcome.Ok
            ? Result.NotFound(LetterMessages.FileGone)
            : Result.Unavailable(last.Reason ?? LetterMessages.MailboxOff);
    }

    private async Task<GmailRead<GmailFile>> ReadAsync(string protectedToken, string gmailId, string partId,
        CancellationToken cancellationToken)
    {
        if (protector.UnprotectToken(protectedToken) is not { } token)
            return GmailRead.Failed<GmailFile>(GmailOutcome.AccessLost, LetterMessages.MailboxOff);
        var access = await gmail.OpenAsync(token, cancellationToken);
        return access.IsOk
            ? await gmail.GetFileAsync(access.Value!, gmailId, partId, cancellationToken)
            : GmailRead.Failed<GmailFile>(access.Outcome, access.Reason ?? LetterMessages.MailboxOff);
    }
}
