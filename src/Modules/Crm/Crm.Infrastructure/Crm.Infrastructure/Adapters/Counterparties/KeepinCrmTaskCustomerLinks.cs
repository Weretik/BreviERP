using System.Globalization;
using Counterparties.Contracts.Customers;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

namespace Crm.Infrastructure.Adapters.Counterparties;

/// <summary>
/// KeepinCRM client ids as clients of «Клієнти» through <see cref="ICustomerDirectory"/> (TSK-002 R-03), in batches of
/// <see cref="BatchSize"/> (the most one Counterparties lookup takes), never per task.
/// </summary>
internal sealed class KeepinCrmTaskCustomerLinks(ICustomerDirectory customers) : IKeepinCrmTaskCustomerLinks
{
    public const int BatchSize = 5000;

    public async Task<IReadOnlyDictionary<long, KeepinCrmTaskLink>> FindAsync(IReadOnlyCollection<long> keepinClientIds,
        CancellationToken cancellationToken)
    {
        var found = new Dictionary<long, KeepinCrmTaskLink>();
        foreach (var batch in keepinClientIds.Distinct().Chunk(BatchSize))
        {
            var keys = batch.Select(x => x.ToString(CultureInfo.InvariantCulture)).ToArray();
            foreach (var customer in await customers.FindByKeepinIdsAsync(keys, cancellationToken))
            {
                if (long.TryParse(customer.KeepinId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
                    found.TryAdd(id, KeepinCrmTaskLink.Customer(customer.PublicId, customer.DisplayName));
            }
        }

        return found;
    }
}
