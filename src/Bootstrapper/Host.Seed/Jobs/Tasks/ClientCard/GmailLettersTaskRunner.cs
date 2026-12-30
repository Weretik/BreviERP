using System.Diagnostics;
using Ardalis.Result;
using Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Host.Seed.Jobs.Tasks.ClientCard;

/// <summary>
/// «Листування Gmail» (MAIL-001 R-12): steps of one window of one mailbox, each in its own scope with one save, until
/// every mailbox is up to date or 8 minutes pass; the next run continues where this one stopped. One mailbox's failure
/// does not stop the others and fails the run at the end with its reason; a mailbox whose consent was withdrawn waits
/// for its owner and is only named in the summary. A save race repeats the step (at most 3 in a row).
/// </summary>
internal sealed class GmailLettersTaskRunner : IScheduledTaskRunner
{
    private static readonly TimeSpan Budget = TimeSpan.FromMinutes(8);
    private const int MaxRacesInRow = 3;

    public string Key => "gmail-letters";

    public async Task<string> RunAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        int added = 0, copies = 0, skipped = 0, races = 0, lost = 0;
        var done = new HashSet<Guid>();
        var failures = new List<string>();
        var upToDate = false;
        while (clock.Elapsed < Budget)
        {
            await using var scope = services.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new SyncMailboxLettersCommand(done), cancellationToken);
            if (result.Status == ResultStatus.Conflict && ++races <= MaxRacesInRow) continue;
            if (!result.IsSuccess) throw new InvalidOperationException(string.Join(" ", result.Errors));

            races = 0;
            var step = result.Value;
            if (!step.Configured) return "Читання пошти не налаштовано: немає ключів Google. Листи не завантажено.";
            if (step.MailboxId is not { } mailbox)
            {
                upToDate = true;
                break;
            }

            (added, copies, skipped) = (added + step.Added, copies + step.Copies, skipped + step.Skipped);
            if (step.Finished) done.Add(mailbox);
            if (step.AccessLost) lost++;
            else if (step.Failure is { } failure) failures.Add(failure);
        }

        logger.LogInformation(
            "Gmail letters: mailboxes {Mailboxes}, added {Added}, copies {Copies}, skipped {Skipped}, access lost {Lost}, failed {Failed}",
            done.Count, added, copies, skipped, lost, failures.Count);
        if (failures.Count > 0)
            throw new InvalidOperationException($"{string.Join(" ", failures.Distinct())} Збережено нових листів: {added}.");
        if (upToDate && done.Count == 0) return "Жодної скриньки не підключено. Листи не завантажено.";

        return $"Нових листів: {added}." +
               (skipped > 0 ? $" Не вдалося прочитати: {skipped}." : string.Empty) +
               (lost > 0 ? $" Потрібно підключити пошту ще раз, скриньок: {lost}." : string.Empty) +
               (upToDate ? string.Empty : " Завантаження історії продовжиться наступного разу.");
    }
}
