using Counterparties.Application.Features.Suppliers.Commands.ResolveSupplierNames;
using Counterparties.Contracts.Suppliers;
using Mediator;

namespace Counterparties.Infrastructure.Contracts.Suppliers;

/// <summary>Supplier names of «Довідники» sheet imports through the Counterparties resolve command.</summary>
internal sealed class SupplierRegistry(ISender sender) : ISupplierRegistry
{
    public async Task<SupplierNameResolution> ResolveAsync(IReadOnlyCollection<string?> names, bool createMissing,
        CancellationToken cancellationToken) =>
        names.Count == 0
            ? new SupplierNameResolution(new Dictionary<string, int>(), [])
            : await sender.Send(new ResolveSupplierNamesCommand(names, createMissing), cancellationToken);
}
