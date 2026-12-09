using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Application.Abstractions.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Commands.DeleteSupplier;

public sealed class DeleteSupplierHandler(ISupplierRepository repository)
    : ICommandHandler<DeleteSupplierCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteSupplierCommand command,
        CancellationToken cancellationToken)
    {
        var entity = await repository.FirstOrDefaultAsync(new SupplierByIdSpec(command.Id), cancellationToken);

        if (entity is null)
            return Result.NotFound();

        entity.MarkDeleted();
        await repository.DeleteAsync(entity, cancellationToken);

        return Result.Success();
    }
}
