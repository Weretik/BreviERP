using BuildingBlocks.Domain.Identifiers.ReferenceData;
using GarmentAccessoryEntity = Reference.Domain.GarmentAccessories.GarmentAccessory;
using Reference.Domain.GarmentAccessories;
using Reference.Domain.GarmentPartOperations;

namespace Reference.Application.Features.GarmentAccessory.Commands.UpdateGarmentAccessory;

public sealed class GarmentAccessoryByIdSpec : Specification<GarmentAccessoryEntity>
{
    public GarmentAccessoryByIdSpec(int id)
    {
        Query.Where(x => x.Id == new GarmentAccessoryId(id));
    }
}
