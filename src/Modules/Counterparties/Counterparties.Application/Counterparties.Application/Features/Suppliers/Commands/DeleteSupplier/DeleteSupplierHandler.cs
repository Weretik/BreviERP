using Counterparties.Application.Features.Suppliers.Shared;
using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Contracts.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.DeleteSupplier;

/// <summary>
/// Deletes a supplier no other module uses (CP-001 R-04); a used one is 409. Every module that stores supplier ids
/// registers an <see cref="ISupplierUsageSource"/> (Reference, Catalog, Warehouse, Purchasing); the loop runs over that
/// short fixed list, not over rows.
/// </summary>
public sealed class DeleteSupplierHandler(ISupplierRepository repository, IEnumerable<ISupplierUsageSource> usages)
    : ICommandHandler<DeleteSupplierCommand, Result>
{
    public const string SupplierInUse = "Постачальник уже використовується (тканини, фурнітура, товари ЗІЗ, склад тканин або закупівлі). Вимкніть його замість видалення.";

    public async ValueTask<Result> Handle(
        DeleteSupplierCommand command,
        CancellationToken cancellationToken)
    {
        var entity = await repository.FirstOrDefaultAsync(new SupplierByIdSpec(command.Id), cancellationToken);

        if (entity is null)
            return Result.NotFound();

        foreach (var usage in usages)
            if (await usage.IsUsedAsync(command.Id, cancellationToken))
                return Result.Conflict(SupplierInUse);

        entity.MarkDeleted();
        await repository.DeleteAsync(entity, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
