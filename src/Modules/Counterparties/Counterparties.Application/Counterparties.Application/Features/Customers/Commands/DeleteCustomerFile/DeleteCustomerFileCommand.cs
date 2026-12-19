using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Application.Features.Customers.Commands.DeleteCustomerFile;

/// <summary>Deletes a file of a client card (CP-003 R-04); any staff member with the Edit action.</summary>
public sealed record DeleteCustomerFileCommand(Guid CustomerId, Guid FileId, CustomerActor Actor) : ICommand<Result>;
