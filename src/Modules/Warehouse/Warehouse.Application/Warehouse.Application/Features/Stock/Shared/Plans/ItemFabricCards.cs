using BuildingBlocks.Domain.Identifiers.Orders;
using Warehouse.Application.Abstractions;
using Warehouse.Domain.Stock;
using Warehouse.Domain.Stock.Movements;
using Warehouse.Domain.Stock.Plans;
using Warehouse.Application.Features.Stock.Shared.Issues;
using Warehouse.Application.Features.Stock.Shared.Operations;

namespace Warehouse.Application.Features.Stock.Shared.Plans;

/// <summary>
/// Builds the «Тканина» card of an item: the plan by part (saved after the first issue) against issues, the pairs of
/// the stock and what open orders hold of them, and the issues with plan and fact.
/// </summary>
public sealed class ItemFabricCards(IWarehouseDbContext db, StockReservations reservations, ItemPlans plans)
{
    public async Task<ProductionItemFabricResponse> BuildAsync(WarehousePlanItem item, WarehouseActor actor,
        CancellationToken cancellationToken)
    {
        var saved = await plans.SavedAsync([item.ItemId], cancellationToken);
        var plan = saved.GetValueOrDefault(item.ItemId);
        var planned = ItemPlans.Apply(item, plan);
        var parts = await reservations.ItemAsync(item, cancellationToken);
        var issues = await db.FabricIssues.AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Movements)
            .ThenInclude(x => x.Stock).Where(x => x.ItemId == new ProductionItemId(item.ItemId)).OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
        var codes = parts.SelectMany(x => FabricAliases.Members(x.Part.FabricCode)).Distinct().ToArray();
        var lines = codes.Length == 0
            ? []
            : await db.FabricStocks.AsNoTracking().Where(x => codes.Contains(x.FabricCode)).ToListAsync(cancellationToken);
        var held = (await reservations.OpenAsync(null, cancellationToken))
            .GroupBy(x => (Code: FabricAliases.Canonical(x.Part.FabricCode), x.Part.ColorKey))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Reserved));
        var active = issues.Where(x => !x.IsReversed).SelectMany(x => x.Lines).ToList();
        var coverage = new FabricCoverage(active);
        var flows = await ItemFabricFlow.ForItemAsync(db, item.ItemId, cancellationToken);
        var cut = Math.Min(Math.Max(1, planned.Quantity),
            issues.Where(x => !x.IsReversed).Sum(x => x.IssuedQuantity ?? 0));

        var rows = parts.Select(x =>
        {
            var pair = new StockPair(x.Part.FabricCode, x.Part.ColorKey, lines);
            var used = coverage.LinesOf(x.Part.Key, x.Part.Layer).ToList();
            var issued = used.Sum(l => l.Meters);
            var stock = pair.Meters;
            // A pair that only replaced this part returns to it too; a pair of another part stays with its own.
            var returned = flows.Where(f => f.FabricCode == pair.Code && f.ColorKey == pair.ColorKey ||
                    !parts.Any(p => IsPair(f, p.Part.FabricCode, p.Part.ColorKey)) &&
                    active.FirstOrDefault(l => !l.IsEmpty && IsPair(f, l.FabricCode, StockColor.Key(l.Color))) is { } first &&
                    used.Contains(first)).Sum(f => f.Returned);
            var consumed = issued - returned;
            var cutPlan = cut >= planned.Quantity ? x.Part.Meters
                : FabricItemPlan.ComparisonPlan(x.Part.Meters, cut, Math.Max(1, planned.Quantity));
            return new FabricPlanPartResponse(x.Part.FabricCode, x.Part.Color, x.Part.ColorKey, x.Part.Layer.ToString(),
                x.Part.Meters, x.Covered, issued, x.Reserved, pair.Lines.FirstOrDefault()?.Id.Value, stock,
                stock - held.GetValueOrDefault((pair.Code, pair.ColorKey)), Math.Max(0m, x.Part.Meters - x.Covered),
                returned, consumed, cutPlan, Math.Max(0m, consumed - x.Part.Meters));
        }).ToList();
        return new ProductionItemFabricResponse(item.OrderId, item.ItemId, item.OrderNumber, item.ClientName,
            item.ModelName, item.OrderVersion, item.IsOpen, item.FabricCode, item.FabricName, planned.Quantity,
            item.HasNorm, plan?.Version ?? 0, ItemPlans.Missing(planned), rows, active.Sum(x => x.Meters),
            issues.Select(i => Map(i, parts)).ToList(), actor.CanIssueFabric(item), cut, flows.Sum(x => x.Returned),
            flows.Select(x => new ItemPairFlowResponse(x.FabricCode, x.ColorKey, x.Color, x.Issued, x.Returned, x.Consumed))
                .ToList(),
            actor.CanMoveStock);
    }

    private static bool IsPair(ItemPairFlow flow, string fabricCode, string colorKey) =>
        flow.ColorKey == colorKey && flow.FabricCode == FabricAliases.Canonical(fabricCode);

    /// <summary>A line saved without a part reads as «Планова» when it is of a planned fabric and colour.</summary>
    private static string Purpose(FabricIssueLine line, IReadOnlyList<ItemReservation> parts) =>
        (line.Plan is null && parts.Any(p => line.IsFor(p.Part.Key, p.Part.Layer))
            ? FabricIssuePurpose.Planned
            : line.Purpose).ToString();

    private static FabricIssueResponse Map(FabricIssue x, IReadOnlyList<ItemReservation> parts) => new(x.Id.Value, x.IssuedOn, x.Note, x.CreatedByName,
        x.CreatedAt, x.IsReversed, x.ReversedAt, x.ReversedByName, x.ReverseReason, x.IssuedQuantity, Comparison(x),
        x.Lines.OrderBy(l => l.Id).Select(l => new FabricIssueLineResponse(l.Id, Purpose(l, parts), l.PlanFabricCode,
            l.PlanColorKey, l.PlannedMeters, l.StockId.Value, l.FabricCode, l.FabricName, l.Color, l.Meters, l.CoveredMeters,
            l.Layer?.ToString(), l.Note, l.IsVoided, l.Movements.OrderBy(m => m.Id.Value).Select(Map).ToList())).ToList());

    private static FabricIssueMovementResponse Map(FabricMovement x) => new(x.Id.Value, x.StockId.Value, x.Revision,
        x.OperationDate, x.Stock.FabricCode, x.Stock.FabricName, x.Stock.Color, -x.Delta, x.Note, x.CreatedByName,
        x.CreatedAt, x.IsVoided, x.CanRevise);

    /// <summary>Plan and fact by planned part: the plan once, the metres of every line of the part summed.</summary>
    public static IReadOnlyList<FabricIssueComparisonResponse> Comparison(FabricIssue issue)
    {
        if (issue.IssuedQuantity is not { } cut) return [];
        return issue.Lines.Where(x => x.Plan is not null).GroupBy(x => x.Plan!).Select(g =>
        {
            var plan = g.First().PlannedMeters ?? 0m;
            var actual = g.Sum(x => x.Meters);
            var color = g.FirstOrDefault(x => x.Purpose == FabricIssuePurpose.Planned)?.Color ?? g.Key.ColorKey;
            return new FabricIssueComparisonResponse(g.Key.FabricCode, g.Key.ColorKey, color, plan, actual,
                actual - plan, decimal.Round(actual / cut, 3));
        }).ToList();
    }
}
