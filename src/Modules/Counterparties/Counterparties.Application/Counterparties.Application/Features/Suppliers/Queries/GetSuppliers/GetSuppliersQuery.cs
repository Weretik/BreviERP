
namespace Counterparties.Application.Features.Suppliers.Queries.GetSuppliers;

public sealed record GetSuppliersQuery : IQuery<Result<List<SupplierRowDTO>>>;
