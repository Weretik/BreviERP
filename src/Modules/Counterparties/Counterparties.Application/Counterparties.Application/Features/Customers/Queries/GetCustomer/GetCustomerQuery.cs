using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
namespace Counterparties.Application.Features.Customers.Queries.GetCustomer;

public sealed record GetCustomerQuery(Guid CustomerId, CustomerActor Actor) : IQuery<Result<CustomerDetail>>;
