using Warehouse.Application.Abstractions;
using Warehouse.Application.Features.Stock.Shared;

namespace Warehouse.Application.Features.Stock.Queries.GetFabricAvailability;

/// <summary>A fabric and colour the manager asks about while the task is still being filled in.</summary>
public sealed record FabricAvailabilityAsk(string FabricCode, string Color);

/// <summary>
/// What the stock can give to a new task for the asked fabric and colour pairs: the balance, what open tasks already
/// hold (booked in the order the tasks were created) and what is free. Reads only; nothing is booked.
/// </summary>
public sealed record GetFabricAvailabilityQuery(WarehouseActor Actor, IReadOnlyList<FabricAvailabilityAsk> Pairs)
    : IQuery<Result<FabricAvailabilityResponse>>;
