using Counterparties.Application.Features.Customers.Shared.Inputs;
namespace Counterparties.Api.Endpoints.Customers.ReviseCustomer;

public sealed record ReviseCustomerRequest(Guid RequestId, long ExpectedRevision, CustomerInput Input, bool Active);
