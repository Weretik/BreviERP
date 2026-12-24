using BuildingBlocks.Infrastructure.Seeding;
using Crm.Application.Features.Tasks.Commands.LinkTasksToCustomers;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Crm.Infrastructure.Persistence.Seeding.Tasks;

/// <summary>
/// Repairs tasks without a client at deploy, after the migrations (CARD-001): the use case reads «Контрагенти» through
/// its contract, which a migration could not do. Safe to repeat.
/// </summary>
public sealed class TaskCustomerLinkSeeder(ISender sender, ILogger<TaskCustomerLinkSeeder> logger) : ISeeder
{
    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new LinkTasksToCustomersCommand(), cancellationToken);
        if (!result.IsSuccess)
        {
            logger.LogWarning("Tasks were not linked to clients; the next deploy tries again. {Errors}",
                string.Join(' ', result.Errors));
            return;
        }

        logger.LogInformation("Tasks linked to clients: {Linked}. Left without a client: {Count} ({Ids})",
            result.Value.Linked, result.Value.Unlinked.Count, string.Join(", ", result.Value.Unlinked));
    }
}
