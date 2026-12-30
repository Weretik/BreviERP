using BuildingBlocks.Application.Idempotency;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Domain.Mailboxes.Reading;
using Microsoft.Extensions.Logging;

namespace Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;

/// <summary>
/// Lists one window, reads the letters it does not know yet and saves them with how far reading got, in one save. A
/// failure keeps what was read and its reason; the window is finished only when every letter in it was tried.
/// </summary>
public sealed class SyncMailboxLettersHandler(
    IGmailConsent consent,
    IGmailReader gmail,
    IMailboxProtector protector,
    IMailboxRepository mailboxes,
    LetterIntake intake,
    ICorrespondenceDbContext db,
    TimeProvider time,
    ILogger<SyncMailboxLettersHandler> logger)
    : ICommandHandler<SyncMailboxLettersCommand, Result<SyncMailboxLettersResponse>>
{
    public const string Concurrent = "Пошта змінилася під час читання. Крок буде повторено.";
    public const string ConnectAgain = "Доступ до пошти втрачено. Підключіть її ще раз.";

    public async ValueTask<Result<SyncMailboxLettersResponse>> Handle(SyncMailboxLettersCommand command,
        CancellationToken cancellationToken)
    {
        if (!consent.IsConfigured) return Result.Success(SyncMailboxLettersResponse.NotConfigured);
        var mailbox = await mailboxes.NextToReadAsync(command.Skip.Select(x => new MailboxId(x)).ToArray(), cancellationToken);
        if (mailbox is null) return Result.Success(SyncMailboxLettersResponse.NothingLeft);
        var now = time.GetUtcNow();
        if (mailbox.NextWindow(now) is not { } window)
            return Result.Success(new SyncMailboxLettersResponse(true, mailbox.Id.Value, 0, 0, 0, true));

        var step = await ReadAsync(mailbox, window, command.MaxLetters, cancellationToken);
        if (step.IsWindowDone) mailbox.Complete(window);
        mailbox.Finish(now, step.Failure, step.AccessLost);
        var saved = await intake.AddAsync(mailbox.Id, step.Letters, now, cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(Concurrent);
        }

        return Result.Success(new SyncMailboxLettersResponse(true, mailbox.Id.Value, saved.Added, saved.Copies,
            step.Skipped + saved.Refused, step.Failure is not null || mailbox.NextWindow(now) is null, step.Failure,
            step.AccessLost));
    }

    private async Task<Step> ReadAsync(Mailbox mailbox, ReadWindow window, int max, CancellationToken cancellationToken)
    {
        if (protector.UnprotectToken(mailbox.ProtectedRefreshToken!) is not { } token)
            return Step.Failed(ConnectAgain, accessLost: true);
        var access = await gmail.OpenAsync(token, cancellationToken);
        if (!access.IsOk) return Step.Failed(access.Reason, access.Outcome == GmailOutcome.AccessLost);
        var listed = await gmail.ListIdsAsync(access.Value!, window.From, window.To, cancellationToken);
        if (!listed.IsOk) return Step.Failed(listed.Reason, listed.Outcome == GmailOutcome.AccessLost);

        var unknown = await intake.UnknownAsync(mailbox.Id, listed.Value!, cancellationToken);
        var letters = new List<LetterFacts>();
        var skipped = 0;
        foreach (var gmailId in unknown.Take(max))
        {
            var read = await gmail.GetLetterAsync(access.Value!, gmailId, cancellationToken);
            switch (read.Outcome)
            {
                case GmailOutcome.Ok:
                    letters.Add(read.Value!);
                    break;
                case GmailOutcome.Missing:
                    break;
                case GmailOutcome.Unreadable:
                    logger.LogWarning("Gmail letter {GmailId} of mailbox {MailboxId} skipped: {Reason}", gmailId,
                        mailbox.Id.Value, read.Reason);
                    skipped++;
                    break;
                default:
                    return new Step(letters, skipped, false, read.Reason, read.Outcome == GmailOutcome.AccessLost);
            }
        }

        return new Step(letters, skipped, unknown.Count <= max, null, false);
    }

    private sealed record Step(IReadOnlyList<LetterFacts> Letters, int Skipped, bool IsWindowDone, string? Failure,
        bool AccessLost)
    {
        public static Step Failed(string? reason, bool accessLost) => new([], 0, false, reason ?? ConnectAgain, accessLost);
    }
}
