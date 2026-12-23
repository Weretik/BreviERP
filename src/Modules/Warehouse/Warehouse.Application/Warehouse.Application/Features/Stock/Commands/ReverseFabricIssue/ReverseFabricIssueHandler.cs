using BuildingBlocks.Domain.Identifiers.Orders;
using Warehouse.Domain.Stock.Plans;
using Warehouse.Application.Abstractions;
using Warehouse.Domain.Stock;
using Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Domain.Stock.Movements;
using Warehouse.Application.Features.Stock.Shared.Operations;
using Warehouse.Application.Features.Stock.Shared.Plans;

namespace Warehouse.Application.Features.Stock.Commands.ReverseFabricIssue;

public sealed class ReverseFabricIssueHandler(IWarehouseProductionReader production, IWarehouseDbContext db,
    StockChanges changes, ItemFabricCards cards, FabricHistory history)
    : ICommandHandler<ReverseFabricIssueCommand, Result<ProductionItemFabricResponse>>
{
    public async ValueTask<Result<ProductionItemFabricResponse>> Handle(ReverseFabricIssueCommand command,
        CancellationToken cancellationToken)
    {
        var issue = await db.FabricIssues.Include(x => x.Lines).ThenInclude(x => x.Movements).ThenInclude(x => x.Stock)
            .SingleOrDefaultAsync(x => x.Id == new FabricIssueId(command.IssueId) && x.OrderId == new ProductionOrderId(command.OrderId), cancellationToken);
        if (issue is null) return Result<ProductionItemFabricResponse>.NotFound(StockMessages.IssueNotFound);
        var item = await production.ItemAsync(issue.OrderId.Value, issue.ItemId.Value, cancellationToken);
        if (item is null) return Result<ProductionItemFabricResponse>.NotFound(StockMessages.ItemNotFound);
        if (!command.Actor.CanMoveStock) return Result<ProductionItemFabricResponse>.Forbidden(StockMessages.CannotIssue);
        if (!item.IsOpen) return Result<ProductionItemFabricResponse>.Conflict(StockMessages.OrderClosed);
        if (item.OrderVersion != command.Input.OrderVersion)
            return Result<ProductionItemFabricResponse>.Conflict(StockMessages.OrderStale);
        if (issue.IsReversed) return Result<ProductionItemFabricResponse>.Conflict(StockMessages.IssueAlreadyReversed);
        var actorName = await changes.ActorNameAsync(command.Actor, cancellationToken);
        if (actorName is null) return Result<ProductionItemFabricResponse>.Forbidden(StockMessages.CannotIssue);

        var now = changes.Now;
        var details = new FabricMovementDetails(DateOnly.FromDateTime(now.UtcDateTime),
            $"Скасування видачі: {command.Input.Reason.Trim()}", Target: issue.Target);
        foreach (var movement in issue.Lines.SelectMany(x => x.Movements).Where(x => !x.IsReversed && !x.IsVoided))
            movement.Stock.Reverse(movement, details, actorName, now);
        issue.Reverse(command.Input.Reason, actorName, now);
        var note = history.Note(issue.OrderId.Value, issue.ItemId.Value,
            $"Скасування видачі {CreateFabricIssueHandler.Meters(issue.Lines.Sum(x => x.Meters))} м", actorName, now);
        var saved = await changes.SaveAsync(cancellationToken);
        if (!saved.IsSuccess) return Result<ProductionItemFabricResponse>.Conflict([.. saved.Errors]);
        await history.SendAsync(note);
        return Result.Success(await cards.BuildAsync(item, command.Actor, cancellationToken));
    }
}
