using Warehouse.Application.Abstractions;
using Warehouse.Domain.Stock;
using Warehouse.Domain.Stock.Movements;
using Warehouse.Domain.Stock.Movements.Identifiers;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Issues;
using Warehouse.Application.Features.Stock.Shared.Operations;
using Warehouse.Application.Features.Stock.Shared.Plans;

namespace Warehouse.Application.Features.Stock.Commands.ReturnItemFabric;

public sealed class ReturnItemFabricHandler(IWarehouseProductionReader production, IWarehouseDbContext db,
    StockChanges changes, StockPairs pairs, StockOperations operations, ItemFabricCards cards, FabricHistory history)
    : ICommandHandler<ReturnItemFabricCommand, Result<ProductionItemFabricResponse>>
{
    public const string Kind = "order-return";

    public async ValueTask<Result<ProductionItemFabricResponse>> Handle(ReturnItemFabricCommand command,
        CancellationToken cancellationToken)
    {
        var input = command.Input;
        var item = await production.ItemAsync(command.OrderId, command.ItemId, cancellationToken);
        if (item is null) return Result<ProductionItemFabricResponse>.NotFound(StockMessages.ItemNotFound);
        if (!command.Actor.CanMoveStock) return Result<ProductionItemFabricResponse>.Forbidden(StockMessages.CannotReturn);
        var hash = StockOperations.Hash(command.Actor.UserId, Kind, new { command.OrderId, command.ItemId, input });
        if (await operations.ReplayAsync(input.OperationId, hash, cancellationToken) is { } replay)
            return replay.IsSuccess
                ? Result.Success(await cards.BuildAsync(item, command.Actor, cancellationToken))
                : Result<ProductionItemFabricResponse>.Conflict([.. replay.Errors]);

        var code = FabricAliases.Canonical(input.FabricCode);
        var key = StockColor.Key(input.Color);
        var flow = (await ItemFabricFlow.ForItemAsync(db, item.ItemId, cancellationToken))
            .FirstOrDefault(x => x.FabricCode == code && x.ColorKey == key);
        if (flow is null || flow.Consumed <= 0)
            return Invalid(nameof(input.FabricCode), StockMessages.NotIssuedToItem);
        if (input.Meters > flow.Consumed) return Invalid(nameof(input.Meters), StockMessages.ReturnTooMuch(flow.Consumed));
        var actorName = await changes.ActorNameAsync(command.Actor, cancellationToken);
        if (actorName is null) return Result<ProductionItemFabricResponse>.Forbidden(StockMessages.CannotReturn);

        var pair = await pairs.LoadAsync(input.FabricCode, input.Color, cancellationToken);
        var now = pairs.Now;
        var details = new FabricMovementDetails(input.ReturnedOn, input.Note, Target: item.Target,
            OperationId: new StockOperationId(input.OperationId));
        var returned = pair.Return(input.Meters, details, actorName, now);
        if (!returned.IsDone) return Invalid(nameof(input.Meters), StockMessages.OutOfRange);
        var note = history.Note(item.OrderId, item.ItemId,
            $"Повернено на склад {Format(input.Meters)} м: {pair.Code}, {flow.Color}", actorName, now);
        var saved = await pairs.SaveAsync(command.Actor, input.OperationId, Kind, hash, pair, returned, cancellationToken);
        if (!saved.IsSuccess) return Result<ProductionItemFabricResponse>.Conflict([.. saved.Errors]);
        await history.SendAsync(note);
        return Result.Success(await cards.BuildAsync(item, command.Actor, cancellationToken));
    }

    private static Result<ProductionItemFabricResponse> Invalid(string field, string message) =>
        Result<ProductionItemFabricResponse>.Invalid(new ValidationError(field, message));

    private static string Format(decimal value) => value.ToString("0.##", CultureInfo.GetCultureInfo("uk-UA"));
}
