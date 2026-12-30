using Ardalis.Result;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shipping.Application.Features.Tracking.Commands.SyncShipmentStatuses;

namespace Host.Seed.Jobs.Tasks.ClientCard;

/// <summary>
/// «Статуси Нової пошти» (SHP-001 R-07): asks Nova Poshta about every unfinished shipment sent in the last 60 days, 100
/// waybills a request, and saves what changed in one save. A save race repeats the run (at most 3 times); a Nova Poshta
/// failure fails the run with its reason after the run is recorded. Without the key nothing runs and the summary says so.
/// </summary>
internal sealed class NovaPoshtaTrackingTaskRunner : IScheduledTaskRunner
{
    private const int MaxRaces = 3;

    public string Key => "nova-poshta-tracking";

    public async Task<string> RunAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var scope = services.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new SyncShipmentStatusesCommand(), cancellationToken);
            if (result.Status == ResultStatus.Conflict && attempt < MaxRaces) continue;
            if (!result.IsSuccess) throw new InvalidOperationException(string.Join(" ", result.Errors));

            var run = result.Value;
            if (!run.Connected) return "Нову пошту не підключено: немає API-ключа. Статуси ТТН не оновлено.";
            logger.LogInformation("Nova Poshta tracking: tracked {Tracked}, checked {Checked}, changed {Changed}",
                run.Tracked, run.Checked, run.Changed);
            return $"Перевірено ТТН: {run.Checked} з {run.Tracked}, змінився статус: {run.Changed}.";
        }
    }
}
