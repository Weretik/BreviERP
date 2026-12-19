namespace Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;

/// <summary>
/// The phone numbers (digits only, one number each) of every contact of a client, for another module that finds the
/// client's calls by number (TEL-001 D2); null when there is no such client.
/// </summary>
public sealed record GetCustomerPhonesQuery(Guid PublicId) : IQuery<IReadOnlyList<string>?>;
