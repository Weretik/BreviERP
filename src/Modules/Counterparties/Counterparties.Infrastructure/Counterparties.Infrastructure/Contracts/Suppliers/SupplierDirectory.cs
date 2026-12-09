using Counterparties.Application.Features.Suppliers.Queries.GetSupplierByName;
using Counterparties.Application.Features.Suppliers.Queries.GetSuppliers;
using Counterparties.Contracts.Suppliers;
using Mediator;

namespace Counterparties.Infrastructure.Contracts.Suppliers;

/// <summary>«Постачальники» for other modules through the Counterparties supplier queries.</summary>
internal sealed class SupplierDirectory(ISender sender) : ISupplierDirectory
{
    public async Task<IReadOnlyList<SupplierInfo>> ListAsync(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSuppliersQuery(), cancellationToken);
        if (result.Status == Ardalis.Result.ResultStatus.NotFound) return [];
        if (!result.IsSuccess) throw new InvalidOperationException("Counterparties suppliers could not be read.");
        return result.Value.Select(x => new SupplierInfo(x.Id, x.Name, x.IsActive, x.KeepinCrmId)).ToArray();
    }

    public async Task<SupplierInfo?> FindByNameAsync(string name, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(name) ? null : await sender.Send(new GetSupplierByNameQuery(name), cancellationToken);
}
