namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;

/// <summary>
/// The client each of these names means, for another module that has only a name (CARD-001). A name is answered only when
/// exactly one card has it, counting display, legal, legal entity and alternative names of the card and of the clients
/// merged into it, and that card is active. Any other name is left out: nothing is guessed.
/// </summary>
public sealed record GetCustomersByNamesQuery(IReadOnlyCollection<string> Names)
    : IQuery<IReadOnlyDictionary<string, NamedCustomer>>;

public sealed record NamedCustomer(long Id, Guid PublicId, string DisplayName);
