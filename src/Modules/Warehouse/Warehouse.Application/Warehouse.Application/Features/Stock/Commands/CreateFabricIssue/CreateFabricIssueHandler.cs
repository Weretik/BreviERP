using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using Warehouse.Domain.Stock.Movements.Identifiers;
using Warehouse.Application.Abstractions;
using Warehouse.Domain.Stock;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Domain.Stock.Movements;
using Warehouse.Domain.Stock.Plans;
using Warehouse.Domain.Stock.Plans.Facts;
using Warehouse.Application.Features.Stock.Shared.Operations;
using Warehouse.Application.Features.Stock.Shared.Plans;

namespace Warehouse.Application.Features.Stock.Commands.CreateFabricIssue;

public sealed class CreateFabricIssueHandler(IWarehouseProductionReader production, IWarehouseDbContext db,
    StockChanges changes, StockPairs pairs, StockOperations operations, ItemPlans plans, StockReservations reservations,
    ItemFabricCards cards, FabricHistory history)
    : ICommandHandler<CreateFabricIssueCommand, Result<ProductionItemFabricResponse>>
{
    public const string Kind = "order-issue";

    public async ValueTask<Result<ProductionItemFabricResponse>> Handle(CreateFabricIssueCommand command,
        CancellationToken cancellationToken)
    {
        var input = command.Input;
        var item = await production.ItemAsync(command.OrderId, command.ItemId, cancellationToken);
        if (item is null) return Result<ProductionItemFabricResponse>.NotFound(StockMessages.ItemNotFound);
        if (!command.Actor.CanMoveStock) return Result<ProductionItemFabricResponse>.Forbidden(StockMessages.CannotIssue);
        var hash = StockOperations.Hash(command.Actor.UserId, Kind,
            new { command.OrderId, command.ItemId, Input = input with { OrderVersion = 0, PlanVersion = 0,
                Lines = input.Lines.Select(x => x with { ExpectedVersion = null }).ToList() } });
        if (await operations.ReplayAsync(input.OperationId, hash, cancellationToken) is { } replay)
            return replay.IsSuccess
                ? Result.Success(await cards.BuildAsync(item, command.Actor, cancellationToken))
                : Result<ProductionItemFabricResponse>.Conflict([.. replay.Errors]);
        if (!item.IsOpen) return Result<ProductionItemFabricResponse>.Conflict(StockMessages.OrderClosed);
        if (item.OrderVersion != input.OrderVersion) return Result<ProductionItemFabricResponse>.Conflict(StockMessages.OrderStale);
        if (input.IssuedQuantity > Math.Max(1, item.Quantity)) return Invalid("IssuedQuantity", StockMessages.IssuedQuantity);
        if (input.UsedProducts > Math.Max(1, item.Quantity)) return Invalid("UsedProducts", StockMessages.UsedProducts);
        var actorName = await changes.ActorNameAsync(command.Actor, cancellationToken);
        if (actorName is null) return Result<ProductionItemFabricResponse>.Forbidden(StockMessages.CannotIssue);

        var plan = await plans.TrackedAsync(item.ItemId, cancellationToken);
        if ((plan?.Version ?? 0) != input.PlanVersion) return Result<ProductionItemFabricResponse>.Conflict(StockMessages.PlanStale);
        var now = pairs.Now;
        if (plan is not null) ItemPlans.Follow(plan, item, actorName, now);
        plan ??= plans.Save(item, actorName, now);
        var planned = ItemPlans.Apply(item, plan);
        var covered = (await reservations.CoveredAsync([item.ItemId], cancellationToken))[item.ItemId];

        // Every pair is loaded and checked before anything is spent; lines of one pair spend it one after another.
        var forms = new List<(FabricIssueLineInput Row, StockPair Pair, FabricItemPlanPart? Part)>();
        var loaded = await pairs.LoadManyAsync(input.Lines.Select(x => (x.FabricCode, x.Color)).ToList(),
            cancellationToken);
        for (var i = 0; i < input.Lines.Count; i++)
        {
            var row = input.Lines[i];
            var pair = loaded[i];
            if (pair.Lines.Count == 0) return Invalid($"Lines[{i}]", StockMessages.NotHeld);
            if (row.ExpectedVersion is { Length: > 0 } version && version != pair.Version)
                return Result<ProductionItemFabricResponse>.Conflict(StockMessages.PairStale);
            FabricItemPlanPart? part = null;
            if (!string.IsNullOrWhiteSpace(row.PlanFabricCode))
            {
                part = plan.Parts.FirstOrDefault(x => x.FabricCode == FabricAliases.Normalize(row.PlanFabricCode) &&
                                                      x.ColorKey == row.PlanColorKey!.Trim());
                if (part is null) return Invalid($"Lines[{i}]", StockMessages.PlanPartNotFound);
            }

            forms.Add((row, forms.FirstOrDefault(x => x.Pair.Code == pair.Code && x.Pair.ColorKey == pair.ColorKey).Pair ?? pair,
                part));
        }

        // «Фактична витрата»: the plan itself finds the part a row closes, so its booking is lifted (WH-D71).
        if (input.IssuedQuantity is null)
        {
            var matched = plan.Match(forms.Select(x => new FabricUse(x.Pair.Code, x.Pair.ColorKey, Role(plan, x.Row, x.Pair), x.Part)).ToList(), covered);
            forms = forms.Select((x, i) => (x.Row, x.Pair, matched[i])).ToList();
        }

        // The stock of a fabric and colour is never spent below zero: the whole request of one pair must fit.
        var shortage = forms.Select((x, i) => (x.Pair, x.Row, Index: i)).GroupBy(x => x.Pair)
            .Select(g => (Index: g.Min(x => x.Index), Held: Math.Max(0m, g.Key.Meters), Asked: g.Sum(x => x.Row.Meters)))
            .Where(x => x.Asked > x.Held).OrderBy(x => x.Index).FirstOrDefault();
        if (shortage.Asked > 0)
            return Invalid($"Lines[{shortage.Index}]", StockMessages.Shortage(shortage.Asked - shortage.Held, shortage.Held));

        var target = item.Target;
        var cut = input.IssuedQuantity ?? plan.Quantity;
        var compared = input.UsedProducts ?? cut;
        var issuedOn = input.Lines.Select(x => x.UsedOn ?? input.IssuedOn).Min();
        var issue = FabricIssue.Create(target, issuedOn, input.Note, actorName, now, issuedQuantity: input.IssuedQuantity,
            operationId: new StockOperationId(input.OperationId), planVersion: plan.Version,
            usedProducts: input.UsedProducts);
        var left = forms.Where(x => x.Part is not null).Select(x => x.Part!).Distinct().ToDictionary(x => x,
            x => Math.Min(FabricItemPlan.ComparisonPlan(x.Meters, cut, plan.Quantity),
                Math.Max(0m, x.Meters - covered.Of(x.Key, x.Layer, x.Meters))));
        var touched = new List<FabricStock>();
        for (var i = 0; i < forms.Count; i++)
        {
            var (row, pair, part) = forms[i];
            var details = new FabricMovementDetails(row.UsedOn ?? input.IssuedOn, row.Note ?? input.Note, Target: target,
                OperationId: new StockOperationId(input.OperationId));
            var spent = pair.Issue(row.Meters, details, actorName, now);
            if (!spent.IsDone) return Invalid($"Lines[{i}]", StockMessages.TooMuch);
            touched.AddRange(spent.Lines);
            var purpose = part is null ? FabricIssuePurpose.Additional
                : FabricAliases.Canonical(part.FabricCode) == pair.Code && part.ColorKey == pair.ColorKey
                    ? FabricIssuePurpose.Planned
                    : FabricIssuePurpose.Replacement;
            var share = 0m;
            if (part is not null)
            {
                // The coverage of a part goes to its lines in order, each up to its metres. An issue by cutting closes the
                // share of the products cut, so its last line takes the rest; usage closes only its metres (WH-D77).
                var last = forms.Skip(i + 1).All(x => x.Part != part);
                share = last && input.IssuedQuantity is not null ? left[part] : Math.Min(row.Meters, left[part]);
                left[part] -= share;
            }

            var layer = part?.Layer ?? Role(plan, row, pair);
            issue.AddLine(purpose, part?.Key,
                part is null ? null : FabricItemPlan.ComparisonPlan(part.Meters, compared, plan.Quantity),
                spent.Movements, share, layer, row.Note);
        }

        db.FabricIssues.Add(issue);
        var note = history.Note(item.OrderId, item.ItemId,
            input.IssuedQuantity is { } products
                ? $"Видано {Meters(issue.Lines.Sum(x => x.Meters))} м на {products} шт."
                : $"Фактична витрата {Meters(issue.Lines.Sum(x => x.Meters))} м{(input.UsedProducts is { } used ? $" на {used} шт." : "")}", actorName, now);
        var saved = await SaveAsync(command.Actor, input.OperationId, hash, touched, issue, forms[0].Pair, cancellationToken);
        if (saved is not null) return saved;
        await history.SendAsync(note);
        return Result.Success(await cards.BuildAsync(item, command.Actor, cancellationToken));
    }

    /// <summary>Restates every touched line, records the operation and saves; null when saved.</summary>
    private async Task<Result<ProductionItemFabricResponse>?> SaveAsync(WarehouseActor actor, Guid operationId,
        string hash, IReadOnlyCollection<FabricStock> touched, FabricIssue issue, StockPair first,
        CancellationToken cancellationToken)
    {
        var lines = touched.Distinct().ToList();
        var ids = lines.Select(x => x.Id).ToArray();
        var savedMovements = await db.FabricMovements.Where(x => ids.Contains(x.StockId)).ToListAsync(cancellationToken);
        foreach (var line in lines) line.Restate(savedMovements.Where(x => x.StockId == line.Id).Concat(line.Movements));
        db.StockOperations.Add(StockOperation.Create(operationId, Kind, hash, new UserId(actor.UserId), first.Code, first.ColorKey,
            first.Lines[0].Color, first.Meters, pairs.Now));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            if (await operations.ReplayAsync(operationId, hash, cancellationToken) is { IsSuccess: true })
                return null;
            return Result<ProductionItemFabricResponse>.Conflict(StockMessages.PairStale);
        }
    }

    /// <summary>The role of the fabric taken: lining left as «Верх» in the form is still lining (WH-D76).</summary>
    private static FabricLayer? Role(FabricItemPlan plan, FabricIssueLineInput row, StockPair pair) =>
        FabricRoles.Of(plan.Parts, pair.Code, pair.Lines[0].FabricName, Layer(row));

    private static FabricLayer? Layer(FabricIssueLineInput row) =>
        row.Layer is null ? null : Enum.Parse<FabricLayer>(row.Layer);

    private static Result<ProductionItemFabricResponse> Invalid(string field, string message) =>
        Result<ProductionItemFabricResponse>.Invalid(new ValidationError(field, message));

    internal static string Meters(decimal value) => value.ToString("0.##", CultureInfo.GetCultureInfo("uk-UA"));
}
