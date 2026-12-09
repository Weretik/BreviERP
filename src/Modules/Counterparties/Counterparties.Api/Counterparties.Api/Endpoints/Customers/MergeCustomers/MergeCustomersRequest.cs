namespace Counterparties.Api.Endpoints.Customers.MergeCustomers;

public sealed record MergeCustomersRequest(Guid RequestId, long ExpectedRevision, Guid VictimId, long VictimRevision, string Reason);
