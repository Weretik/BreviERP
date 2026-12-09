using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
namespace Counterparties.Application.Features.Customers.Commands.SaveCustomerContact;

public sealed record SaveCustomerContactCommand(Guid CustomerId, Guid? ContactId, long ExpectedRevision, ContactInput Input, Guid RequestId, CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
