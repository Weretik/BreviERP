
namespace Counterparties.Application.Features.Suppliers.Commands.UpdateSupplier;

public sealed record UpdateSupplierCommand(int Id, UpdateSupplierCommandRequest Request) : ICommand<Result>;
