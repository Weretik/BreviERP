using Counterparties.Application.Features.Customers.Commands.SaveCustomerContact;
namespace Counterparties.Api.Endpoints.Customers.Shared;

public sealed record SaveCustomerContactRequest(Guid RequestId, long ExpectedRevision, ContactInput Input);
