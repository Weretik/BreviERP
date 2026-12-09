using BuildingBlocks.Application.DomainEvents;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Contracts.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.ResolveSupplierNames;

/// <summary>
/// Resolves the supplier names of a sheet import in one load and, when asked, saves the new manual suppliers in one
/// save. A repeat finds the suppliers the first run created, so it creates nothing (idempotent by name key).
/// </summary>
public sealed class ResolveSupplierNamesHandler(IDomainEventSuppression domainEvents, ISupplierRepository repository)
    : ICommandHandler<ResolveSupplierNamesCommand, SupplierNameResolution>
{
    public async ValueTask<SupplierNameResolution> Handle(ResolveSupplierNamesCommand command,
        CancellationToken cancellationToken)
    {
        domainEvents.Suppress(); // part of an import: one job, not one action per supplier (ACT-001 R-08)
        var resolver = new SupplierNameResolver(await repository.ListAsync(cancellationToken));
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var name in command.Names)
            ids[name?.Trim() ?? string.Empty] = resolver.Resolve(name).Id.Value;

        if (command.CreateMissing && resolver.Created.Count > 0)
        {
            await repository.AddRangeAsync(resolver.Created, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
        }
        return new SupplierNameResolution(ids, resolver.Created.Select(x => x.Name).ToList());
    }
}
