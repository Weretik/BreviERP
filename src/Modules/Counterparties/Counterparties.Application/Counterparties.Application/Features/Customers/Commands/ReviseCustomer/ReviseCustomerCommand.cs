using Counterparties.Application.Features.Customers.Shared.Inputs;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
namespace Counterparties.Application.Features.Customers.Commands.ReviseCustomer;

public sealed record ReviseCustomerCommand(Guid CustomerId, long ExpectedRevision, CustomerInput Input, bool Active, Guid RequestId, CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
