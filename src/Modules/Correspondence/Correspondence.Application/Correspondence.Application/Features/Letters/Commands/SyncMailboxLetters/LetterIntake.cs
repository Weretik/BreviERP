namespace Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;

/// <summary>What was done with the letters read; <paramref name="Refused"/> broke a rule of the letter.</summary>
public sealed record IntakeResult(int Added, int Copies, int Refused);

/// <summary>
/// Adds letters by their key and copies by mailbox and Gmail id (MAIL-001 D3): the same letter from two mailboxes is one
/// letter. Known letters are loaded in one read; the caller saves.
/// </summary>
public sealed class LetterIntake(ILetterRepository letters, IMailboxRepository mailboxes)
{
    /// <summary>Of the listed ids, those not saved yet, in the same order.</summary>
    public async Task<IReadOnlyList<string>> UnknownAsync(MailboxId mailbox, IReadOnlyList<string> gmailIds,
        CancellationToken cancellationToken)
    {
        if (gmailIds.Count == 0) return [];
        var known = await letters.FindKnownGmailIdsAsync(mailbox, gmailIds, cancellationToken);
        return gmailIds.Where(x => !known.Contains(x)).Distinct(StringComparer.Ordinal).ToArray();
    }

    public async Task<IntakeResult> AddAsync(MailboxId mailbox, IReadOnlyList<LetterFacts> facts, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (facts.Count == 0) return new IntakeResult(0, 0, 0);
        var own = await mailboxes.ListAddressesAsync(cancellationToken);
        var keys = facts.Select(x => Key(x, mailbox)).Distinct().ToArray();
        var known = (await letters.ListByKeysAsync(keys, cancellationToken)).ToDictionary(x => x.Key);
        int added = 0, copies = 0, refused = 0;
        foreach (var item in facts)
        {
            if (known.TryGetValue(Key(item, mailbox), out var letter))
            {
                var copy = letter.AddCopy(item, mailbox, own);
                if (copy.IsFailure) refused++;
                else if (copy.Value) copies++;
                continue;
            }

            var received = Letter.Receive(item, mailbox, own, now);
            if (received.IsFailure)
            {
                refused++;
                continue;
            }

            letters.Add(received.Value);
            known[received.Value.Key] = received.Value;
            added++;
        }

        return new IntakeResult(added, copies, refused);
    }

    private static LetterKey Key(LetterFacts facts, MailboxId mailbox) =>
        LetterKey.Of(facts.MessageId, mailbox.Value, facts.GmailId);
}
