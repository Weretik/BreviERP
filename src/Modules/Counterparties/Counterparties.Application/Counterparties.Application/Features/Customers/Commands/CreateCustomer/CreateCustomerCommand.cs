using Counterparties.Application.Features.Customers.Shared.Inputs;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
namespace Counterparties.Application.Features.Customers.Commands.CreateCustomer;

public sealed record CreateCustomerCommand(CustomerInput Input, Guid RequestId, CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
