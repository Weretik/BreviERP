using Counterparties.Application.Features.Customers.Commands.SaveLegalEntity;

namespace Counterparties.Api.Endpoints.CustomerNames.SaveLegalEntity;

public sealed record SaveLegalEntityRequest(Guid RequestId, long ExpectedRevision, LegalEntityInput Input);
