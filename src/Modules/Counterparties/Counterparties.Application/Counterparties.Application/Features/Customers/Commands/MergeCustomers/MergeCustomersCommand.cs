using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
namespace Counterparties.Application.Features.Customers.Commands.MergeCustomers;

public sealed record MergeCustomersCommand(Guid CustomerId, Guid VictimId, long ExpectedRevision, long VictimRevision, string Reason, Guid RequestId, CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
