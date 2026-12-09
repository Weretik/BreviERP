using Counterparties.Application.Features.Customers.Shared.Inputs;
namespace Counterparties.Api.Endpoints.Customers.CreateCustomer;

public sealed record CreateCustomerRequest(Guid RequestId, CustomerInput Input);
