using System.Diagnostics;
using Ardalis.Result;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Telephony.Application.Features.Calls.Commands.SyncBinotelCalls;

namespace Host.Seed.Jobs.Tasks.ClientCard;

/// <summary>
/// «Дзвінки Binotel» (TEL-001 R-04): steps of 30 windows, each in its own scope with one save, until the history is
/// complete and the recent period caught up, or 25 minutes pass; the next run continues where this one stopped. A
/// Binotel failure fails the run with its reason after the read part is saved; a save race repeats the step (at most 3
/// in a row). Without key and secret nothing runs and the summary says so.
/// </summary>
internal sealed class BinotelCallsTaskRunner : IScheduledTaskRunner
{
    private static readonly TimeSpan Budget = TimeSpan.FromMinutes(25);
    private const int MaxRacesInRow = 3;

    public string Key => "binotel-calls";

    public async Task<string> RunAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        int steps = 0, received = 0, added = 0, updated = 0, skipped = 0, races = 0;
        SyncBinotelCallsResponse? last = null;
        while (clock.Elapsed < Budget)
        {
            await using var scope = services.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new SyncBinotelCallsCommand(), cancellationToken);
            if (result.Status == ResultStatus.Conflict && ++races <= MaxRacesInRow) continue;
            if (!result.IsSuccess) throw new InvalidOperationException(string.Join(" ", result.Errors));

            races = 0;
            last = result.Value;
            if (!last.Connected) return "Binotel не підключено: немає ключа і секрету API. Дзвінки не завантажено.";
            steps++;
            (received, added, updated, skipped) =
                (received + last.Received, added + last.Added, updated + last.Updated, skipped + last.Skipped.Count);
            foreach (var reason in last.Skipped.Take(5)) logger.LogWarning("Binotel call skipped: {Reason}", reason);
            if (last.HistoryComplete && last.CaughtUp) break;
        }

        logger.LogInformation(
            "Binotel calls: steps {Steps}, received {Received}, added {Added}, updated {Updated}, skipped {Skipped}",
            steps, received, added, updated, skipped);
        var history = last is null ? string.Empty
            : last.HistoryComplete ? " Історію завантажено повністю."
            : $" Історію завантажено до {last.HistoryReachedAt:dd.MM.yyyy}, продовження — наступним запуском.";
        return $"Дзвінків отримано {received}: нових {added}, оновлено {updated}, пропущено {skipped}.{history}";
    }
}
