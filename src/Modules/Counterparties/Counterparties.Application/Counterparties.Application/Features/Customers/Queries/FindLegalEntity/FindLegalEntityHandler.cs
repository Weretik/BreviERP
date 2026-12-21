using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Application.Features.Customers.Queries.FindLegalEntity;

public sealed class FindLegalEntityHandler(ICustomerReadRepository customers)
    : IQueryHandler<FindLegalEntityQuery, LegalEntityRow?>
{
    public async ValueTask<LegalEntityRow?> Handle(FindLegalEntityQuery query, CancellationToken cancellationToken) =>
        await customers.FirstOrDefaultAsync(new LegalEntitySpec(query.Id), cancellationToken);
}
