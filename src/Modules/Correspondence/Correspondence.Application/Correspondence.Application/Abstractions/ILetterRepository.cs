namespace Correspondence.Application.Abstractions;

/// <summary>Letters for commands, tracked; never saves on its own (the handler saves once).</summary>
public interface ILetterRepository
{
    /// <summary>The letters with these keys, in one read.</summary>
    Task<IReadOnlyList<Letter>> ListByKeysAsync(IReadOnlyCollection<LetterKey> keys, CancellationToken cancellationToken);

    /// <summary>Of <paramref name="ids"/>, the letters that have a copy in a mailbox of <paramref name="owner"/>.</summary>
    Task<IReadOnlyList<Letter>> ListOwnAsync(UserId owner, IReadOnlyCollection<LetterId> ids,
        CancellationToken cancellationToken);

    /// <summary>Which of <paramref name="gmailIds"/> are already saved for the mailbox.</summary>
    Task<IReadOnlySet<string>> FindKnownGmailIdsAsync(MailboxId mailbox, IReadOnlyCollection<string> gmailIds,
        CancellationToken cancellationToken);

    void Add(Letter letter);
}
