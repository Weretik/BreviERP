
namespace Counterparties.Application.Features.Suppliers.Commands.CreateSupplier;

public sealed record CreateSupplierCommand(CreateSupplierCommandRequest Request) : ICommand<Result<int>>;
