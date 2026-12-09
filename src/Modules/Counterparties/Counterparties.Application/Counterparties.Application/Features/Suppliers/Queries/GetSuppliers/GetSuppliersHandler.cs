using SupplierEntity = Counterparties.Domain.Suppliers.Supplier;
using Counterparties.Application.Abstractions.Suppliers;

namespace Counterparties.Application.Features.Suppliers.Queries.GetSuppliers;

public sealed class GetSuppliersHandler(ISupplierReadRepository repository)
    : IQueryHandler<GetSuppliersQuery, Result<List<SupplierRowDTO>>>
{
    public async ValueTask<Result<List<SupplierRowDTO>>> Handle(
        GetSuppliersQuery query,
        CancellationToken cancellationToken)
    {
        var result = await repository.ListAsync(new GetSuppliersSpec(), cancellationToken);

        if (result is { Count: 0 })
            return Result.NotFound();

        return Result.Success(result);
    }
}
