namespace Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;

/// <summary>What one step did.</summary>
/// <param name="Configured">False without the Google client: nothing ran (D7).</param>
/// <param name="MailboxId">The mailbox read; null when none is left to read.</param>
/// <param name="Finished">This run has nothing more to read there: it is up to date or failed.</param>
/// <param name="Failure">Why reading stopped, without addresses or content.</param>
/// <param name="AccessLost">The owner must connect the mailbox again; not a fault of the run.</param>
public sealed record SyncMailboxLettersResponse(bool Configured, Guid? MailboxId, int Added, int Copies, int Skipped,
    bool Finished, string? Failure = null, bool AccessLost = false)
{
    public static SyncMailboxLettersResponse NotConfigured { get; } = new(false, null, 0, 0, 0, true);
    public static SyncMailboxLettersResponse NothingLeft { get; } = new(true, null, 0, 0, 0, true);
}
