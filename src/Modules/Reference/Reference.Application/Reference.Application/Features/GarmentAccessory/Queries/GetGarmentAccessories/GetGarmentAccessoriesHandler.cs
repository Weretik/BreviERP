using Counterparties.Contracts.Suppliers;
using GarmentAccessoryEntity = Reference.Domain.GarmentAccessories.GarmentAccessory;
using Reference.Application.Abstractions;

namespace Reference.Application.Features.GarmentAccessory.Queries.GetGarmentAccessories;

public sealed class GetGarmentAccessoriesHandler(
    IReferenceReadRepository<GarmentAccessoryEntity> repository,
    ISupplierDirectory supplierDirectory)
    : IQueryHandler<GetGarmentAccessoriesQuery, Result<List<GarmentAccessoryRowDTO>>>
{
    public async ValueTask<Result<List<GarmentAccessoryRowDTO>>> Handle(
        GetGarmentAccessoriesQuery query,
        CancellationToken cancellationToken)
    {
        var accessories = await repository.ListAsync(new GetGarmentAccessoriesSpec(), cancellationToken);

        if (accessories is { Count: 0 })
            return Result.NotFound();

        var suppliers = await supplierDirectory.ListAsync(cancellationToken);
        var supplierNamesById = suppliers.ToDictionary(x => x.Id, x => x.Name);

        var result = accessories
            .Select(x => new GarmentAccessoryRowDTO(
                x.Id,
                x.Name,
                x.Price,
                supplierNamesById.GetValueOrDefault(x.SupplierId, "-"),
                x.Code,
                x.Unit,
                x.PriceUpdatedAt,
                x.IsActive,
                x.Comment))
            .ToList();

        return Result.Success(result);
    }
}
