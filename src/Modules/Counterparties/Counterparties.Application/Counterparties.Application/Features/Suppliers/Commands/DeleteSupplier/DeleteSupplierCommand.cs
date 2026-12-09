namespace Counterparties.Application.Features.Suppliers.Commands.DeleteSupplier;

public sealed record DeleteSupplierCommand(int Id) : ICommand<Result>;
