namespace Crm.Application.Features.Quotes.Queries.GetQuoteNumbersForCustomers;

/// <summary>
/// The numbers of every КП made for these clients, for another module that stored a КП number only, such as orders
/// moved from the old «Цех» (CARD-001 R-04). Numbers only, so no manager access rule applies.
/// </summary>
public sealed record GetQuoteNumbersForCustomersQuery(IReadOnlyCollection<Guid> CustomerPublicIds)
    : IQuery<IReadOnlyList<string>>;
