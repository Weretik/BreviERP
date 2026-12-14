using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Plans;

namespace Warehouse.Application.Features.Stock.Commands.ReturnItemFabric;

/// <summary>
/// «Повернення на склад» (PRD-D74): unused fabric of an order item comes back to its pair. Never more than the item got
/// of that pair and did not return yet; allowed on a closed order too, because leftovers come back after sewing. The
/// operation id makes a repeat return nothing twice.
/// </summary>
public sealed record ReturnItemFabricCommand(WarehouseActor Actor, int OrderId, int ItemId, ReturnItemFabricInput Input)
    : ICommand<Result<ProductionItemFabricResponse>>;
