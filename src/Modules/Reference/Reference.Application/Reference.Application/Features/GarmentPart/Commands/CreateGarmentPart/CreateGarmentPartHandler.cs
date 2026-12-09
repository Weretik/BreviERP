using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Reference.Domain.GarmentAccessories;
using Reference.Domain.GarmentPartOperations;
using GarmentPartEntity = Reference.Domain.GarmentParts.GarmentPart;
using Reference.Application.Abstractions;
using Reference.Domain.GarmentParts;
using Reference.Application.Features.GarmentPart.Commands.CreateGarmentPart.Specs;
using BuildingBlocks.Application;

namespace Reference.Application.Features.GarmentPart.Commands.CreateGarmentPart;

public sealed class CreateGarmentPartHandler(IReferenceRepository<GarmentPartEntity> repository)
    : ICommandHandler<CreateGarmentPartCommand, Result<int>>
{
    public async ValueTask<Result<int>> Handle(
        CreateGarmentPartCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.Request;
        var id = GarmentPartId.From(request.Id);
        var name = request.Name.Trim();

        var idExists = await repository.AnyAsync(new GarmentPartByIdSpec(request.Id), cancellationToken);
        var nameExists = await repository.AnyAsync(new GarmentPartByNameSpec(name), cancellationToken);

        if (idExists || nameExists)
        {
            var validationErrors = new List<ValidationError>();

            if (idExists)
            {
                validationErrors.Add(new ValidationError(
                    "Request.Id",
                    "Частина виробу з таким ідентифікатором уже існує."));
            }

            if (nameExists)
            {
                validationErrors.Add(new ValidationError(
                    "Request.Name",
                    "Частина виробу з такою назвою уже існує."));
            }

            return Result.Invalid(validationErrors);
        }

        var created = GarmentPartEntity.Create(id, name);
        if (created.IsFailure) return created.Error!.ToResult<int>();
        var entity = created.Value;

        await repository.AddAsync(entity, cancellationToken);

        return Result.Success(entity.Id.Value);
    }
}
