using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Contracts.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.DeleteSupplier;

/// <summary>Deletes a supplier no other module uses (CP-001 R-04); a used one is 409.</summary>
public sealed class DeleteSupplierHandler(ISupplierRepository repository, IEnumerable<ISupplierUsageSource> usages)
    : ICommandHandler<DeleteSupplierCommand, Result>
{
    public const string SupplierInUse = "Постачальника вказано в тканинах або фурнітурі. Спершу змініть їх або вимкніть постачальника.";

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
