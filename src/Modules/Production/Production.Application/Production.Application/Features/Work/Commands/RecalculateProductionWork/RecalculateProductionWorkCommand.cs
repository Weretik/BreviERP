using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Work.Shared;

namespace Production.Application.Features.Work.Commands.RecalculateProductionWork;

/// <summary>
/// «Перерахувати за новою розцінкою» (PRD-D71): the records of the item in open payroll months take the item's current
/// sewing rate; records of closed months keep theirs (PRD-D72). A repeat finds nothing to change.
/// </summary>
public sealed record RecalculateProductionWorkCommand(ProductionActor Actor, int OrderId, int ItemId)
    : ICommand<Result<ProductionItemWorkResponse>>;
