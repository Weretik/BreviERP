namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFileContent;

/// <summary>Where a not deleted file of the client is stored.</summary>
public sealed record CustomerFileSource(string Name, string ContentType, long Bytes, string StorageKey);
