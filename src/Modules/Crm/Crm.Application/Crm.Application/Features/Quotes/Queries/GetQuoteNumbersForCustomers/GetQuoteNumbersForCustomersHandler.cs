using Crm.Application.Abstractions.Quotes;

namespace Crm.Application.Features.Quotes.Queries.GetQuoteNumbersForCustomers;

public sealed class GetQuoteNumbersForCustomersHandler(IQuoteStore store)
    : IQueryHandler<GetQuoteNumbersForCustomersQuery, IReadOnlyList<string>>
{
    public async ValueTask<IReadOnlyList<string>> Handle(GetQuoteNumbersForCustomersQuery query,
        CancellationToken cancellationToken)
    {
        var ids = query.CustomerPublicIds.Distinct().ToList();
        return await store.Quotes.AsNoTracking()
            .Where(x => x.CustomerPublicId != null && ids.Contains(x.CustomerPublicId.Value))
            .Select(x => x.Number).Distinct().ToListAsync(cancellationToken);
    }
}
