using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Application.Features.Suppliers.Commands.UpdateSupplier;

namespace Counterparties.Application.Features.Suppliers.Commands.UpdateSupplierBreviFields;

public sealed class UpdateSupplierBreviFieldsHandler(ISupplierRepository repository)
    : ICommandHandler<UpdateSupplierBreviFieldsCommand, Result>
{
    public async ValueTask<Result> Handle(
        UpdateSupplierBreviFieldsCommand command,
        CancellationToken cancellationToken)
    {
        var entity = await repository.FirstOrDefaultAsync(new SupplierByIdSpec(command.Id), cancellationToken);
        if (entity is null)
            return Result.NotFound();

        entity.SetActive(command.IsActive);
        entity.SetNotes(command.Notes);
        await repository.UpdateAsync(entity, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
