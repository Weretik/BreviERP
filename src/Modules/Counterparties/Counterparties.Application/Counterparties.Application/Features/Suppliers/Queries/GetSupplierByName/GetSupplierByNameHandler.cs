using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Contracts.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Queries.GetSupplierByName;

public sealed class GetSupplierByNameHandler(ISupplierReadRepository repository)
    : IQueryHandler<GetSupplierByNameQuery, SupplierInfo?>
{
    public async ValueTask<SupplierInfo?> Handle(GetSupplierByNameQuery query, CancellationToken cancellationToken) =>
        await repository.FirstOrDefaultAsync(new SupplierByNameInfoSpec(query.Name.Trim()), cancellationToken);
}
