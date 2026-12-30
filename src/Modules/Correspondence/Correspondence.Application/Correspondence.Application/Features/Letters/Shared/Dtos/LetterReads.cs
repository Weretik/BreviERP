namespace Correspondence.Application.Features.Letters.Shared.Dtos;

/// <summary>Reads letters of an already checked scope into what the admin shows; no tracking, no body in lists.</summary>
public static class LetterReads
{
    public static string DirectionName(LetterDirection direction) =>
        direction == LetterDirection.Incoming ? "incoming" : "outgoing";

    /// <summary>One page, newest first.</summary>
    public static async Task<IReadOnlyList<LetterRowDto>> PageAsync(this ICorrespondenceDbContext db,
        IQueryable<Letter> letters, int page, int pageSize, CancellationToken cancellationToken)
    {
        var rows = await letters.OrderByDescending(x => x.SentAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).AsSplitQuery()
            .Select(x => new
            {
                x.Id, x.SentAt, x.Direction, x.Subject, x.Snippet, x.HasFiles, x.Placement,
                People = x.Addresses.Where(a => a.IsCounterpart).Select(a => new { a.Address, a.Name }).ToList(),
                Mailboxes = x.Copies.Select(c => c.MailboxId).ToList()
            }).ToListAsync(cancellationToken);
        var owners = await db.OwnerNamesAsync(rows.SelectMany(x => x.Mailboxes), cancellationToken);

        return rows.Select(x => new LetterRowDto(x.Id.Value, x.SentAt, DirectionName(x.Direction), x.Subject, x.Snippet,
            x.People.DistinctBy(p => p.Address).Select(p => new LetterPersonDto(p.Address, p.Name)).ToArray(),
            Names(x.Mailboxes, owners), x.HasFiles, x.Placement == LetterPlacement.Attached)).ToArray();
    }

    /// <summary>One letter of the scope; null when it is not there.</summary>
    public static async Task<LetterDto?> OpenAsync(this ICorrespondenceDbContext db, IQueryable<Letter> letters,
        LetterId id, UserId reader, CancellationToken cancellationToken)
    {
        var letter = await letters.Where(x => x.Id == id).AsSplitQuery().SingleOrDefaultAsync(cancellationToken);
        if (letter is null) return null;
        var mailboxes = letter.Copies.Select(x => x.MailboxId).Distinct().ToList();
        var owners = await db.OwnerNamesAsync(mailboxes, cancellationToken);
        var canReturn = letter.Placement == LetterPlacement.Attached && await db.Mailboxes.AsNoTracking()
            .AnyAsync(x => mailboxes.Contains(x.Id) && x.OwnerId == reader, cancellationToken);

        return new LetterDto(letter.Id.Value, letter.SentAt, DirectionName(letter.Direction), letter.Subject, letter.Body,
            People(letter, ParticipantRole.From), People(letter, ParticipantRole.To), People(letter, ParticipantRole.Cc),
            People(letter, ParticipantRole.Bcc),
            letter.Attachments.OrderBy(x => x.IsInline).ThenBy(x => x.PartId, StringComparer.Ordinal)
                .Select(x => new LetterFileDto(x.PartId, x.FileName, x.ContentType, x.Size, x.IsInline)).ToArray(),
            Names(mailboxes, owners), canReturn);
    }

    private static async Task<Dictionary<MailboxId, string>> OwnerNamesAsync(this ICorrespondenceDbContext db,
        IEnumerable<MailboxId> mailboxes, CancellationToken cancellationToken)
    {
        var ids = mailboxes.Distinct().ToList();
        return await db.Mailboxes.AsNoTracking().Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.OwnerName, cancellationToken);
    }

    private static string[] Names(IEnumerable<MailboxId> mailboxes, Dictionary<MailboxId, string> owners) =>
        mailboxes.Select(x => owners.GetValueOrDefault(x)).OfType<string>().Distinct().Order(StringComparer.Ordinal).ToArray();

    private static LetterPersonDto[] People(Letter letter, ParticipantRole role) =>
        letter.Addresses.Where(x => x.Role == role).Select(x => new LetterPersonDto(x.Address, x.Name)).ToArray();
}
