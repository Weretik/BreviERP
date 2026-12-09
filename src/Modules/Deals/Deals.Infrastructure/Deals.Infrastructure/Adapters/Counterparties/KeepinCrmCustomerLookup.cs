using Counterparties.Contracts.Customers;
using Deals.Application.Abstractions.KeepinCrm;

namespace Deals.Infrastructure.Adapters.Counterparties;

/// <summary>
/// «Контрагенти › Клієнти» (Counterparties) by KeepinCRM client id through <see cref="ICustomerDirectory"/>: one call
/// for the whole import, split only at the directory's limit of <see cref="BatchSize"/> ids.
/// </summary>
internal sealed class KeepinCrmCustomerLookup(ICustomerDirectory customers) : IKeepinCrmCustomerLookup
{
    public const int BatchSize = 5000;

    public async Task<IReadOnlyDictionary<string, KeepinCrmCustomerMatch>> FindAsync(
        IReadOnlyCollection<string> keepinClientIds, CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, KeepinCrmCustomerMatch>(StringComparer.Ordinal);
        foreach (var batch in keepinClientIds.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal)
                     .Chunk(BatchSize))
        {
            foreach (var customer in await customers.FindByKeepinIdsAsync(batch, cancellationToken))
            {
                if (customer.KeepinId is { } keepinId)
                    found.TryAdd(keepinId, new KeepinCrmCustomerMatch(customer.PublicId, customer.DisplayName));
            }
        }

        return found;
    }
}
