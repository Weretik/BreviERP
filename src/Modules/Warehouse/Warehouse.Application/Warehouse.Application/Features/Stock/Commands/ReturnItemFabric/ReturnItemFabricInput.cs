namespace Warehouse.Application.Features.Stock.Commands.ReturnItemFabric;

/// <summary>«Повернути на склад»: the pair, the metres that came back and the day (PRD-D74).</summary>
public sealed record ReturnItemFabricInput(
    Guid OperationId,
    string FabricCode,
    string Color,
    decimal Meters,
    DateOnly ReturnedOn,
    string? Note);
