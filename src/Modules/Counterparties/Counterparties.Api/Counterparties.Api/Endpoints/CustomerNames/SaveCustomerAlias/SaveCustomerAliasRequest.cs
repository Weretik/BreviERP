namespace Counterparties.Api.Endpoints.CustomerNames.SaveCustomerAlias;

public sealed record SaveCustomerAliasRequest(Guid RequestId, long ExpectedRevision, string Name);
