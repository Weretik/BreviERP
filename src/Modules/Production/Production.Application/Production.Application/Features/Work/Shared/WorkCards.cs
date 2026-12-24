using BuildingBlocks.Domain.Identifiers.Orders;
using Production.Application.Abstractions;
using Production.Domain.Orders;
using Production.Domain.Work;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Orders.Shared.Validation;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.Work.Shared.Figures;

namespace Production.Application.Features.Work.Shared;

/// <summary>Builds «Робота» of an item and maps records; counts what the plan already holds.</summary>
public sealed class WorkCards(IProductionDbContext db, WorkPay pay)
{
    /// <summary>Pieces of the plan done by kind (records not cancelled and not over plan), per item.</summary>
    public async Task<Dictionary<ProductionItemId, WorkDone>> DoneAsync(IReadOnlyCollection<ProductionItemId> itemIds,
        CancellationToken cancellationToken)
    {
        var rows = await db.Work.AsNoTracking()
            .Where(x => itemIds.Contains(x.ItemId) && x.VoidedAt == null && !x.OverPlan)
            .GroupBy(x => new { x.ItemId, x.Kind })
            .Select(g => new { g.Key.ItemId, g.Key.Kind, Quantity = g.Sum(x => x.Quantity) })
            .ToListAsync(cancellationToken);
        return itemIds.ToDictionary(id => id, id => new WorkDone(
            rows.Where(x => x.ItemId == id && x.Kind == ProductionWorkKind.Sewing).Sum(x => x.Quantity),
            rows.Where(x => x.ItemId == id && x.Kind == ProductionWorkKind.Cutting).Sum(x => x.Quantity)));
    }

    public async Task<ProductionItemWorkResponse> BuildAsync(ProductionOrder order, ProductionItem item,
        ProductionActor actor, CancellationToken cancellationToken)
    {
        var rows = await db.Work.AsNoTracking().Where(x => x.ItemId == item.Id)
            .OrderByDescending(x => x.WorkDate).ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
        var amounts = await pay.AmountsAsync(rows, cancellationToken);
        var over = WorkOverPlan.Of(item.Quantity,
            [.. rows.Where(x => !x.IsVoided).Select(x => new WorkPieces(x.Kind, x.Quantity, x.OverPlan, x.Reason))]);
        var counted = rows.Where(x => x.CountsToPlan).ToList();
        var canRecord = actor.CanRecordWork(order) && item.SewingRate is > 0;
        var closed = await ClosedMonthsAsync(rows, cancellationToken);
        var other = rows.Where(x => !x.IsVoided && item.SewingRate is > 0 && x.Rate != item.SewingRate).ToList();
        var stale = other.Count(x => !closed.Contains(PayrollMonths.Of(x.WorkDate)));
        var cannot = !actor.CanRecordWork(order) ? (actor.SeesWork && !order.IsDeleted ? WorkMessages.NotNew : null)
            : item.SewingRate is > 0 ? null : WorkMessages.NoRate;
        return new ProductionItemWorkResponse(order.Id.Value, item.Id.Value, order.Number, item.ModelName, item.Quantity,
            item.SewingRate,
            counted.Where(x => x.Kind == ProductionWorkKind.Sewing).Sum(x => x.Quantity),
            counted.Where(x => x.Kind == ProductionWorkKind.Cutting).Sum(x => x.Quantity),
            over.Sewn, over.Cut, over.Reasons,
            [.. rows.Select(x => Map(x, amounts[x.Id], order.Number, order.ClientName, item.ModelName))],
            canRecord, cannot, stale, other.Count - stale, stale > 0 && actor.CanRecalculateWork(order));
    }

    /// <summary>The closed payroll months among the months of the given records.</summary>
    public async Task<HashSet<DateOnly>> ClosedMonthsAsync(IEnumerable<ProductionWork> rows,
        CancellationToken cancellationToken)
    {
        var months = rows.Select(x => PayrollMonths.Of(x.WorkDate)).Distinct().ToArray();
        if (months.Length == 0) return [];
        return (await db.PayrollMonths.AsNoTracking().Where(x => months.Contains(x.Month) && x.ClosedAt != null)
            .Select(x => x.Month).ToListAsync(cancellationToken)).ToHashSet();
    }

    public static ProductionWorkResponse Map(ProductionWork x, decimal amount, int orderNumber, string clientName,
        string modelName) =>
        new(x.Id.Value, x.OrderId.Value, orderNumber, clientName, x.ItemId.Value, modelName, x.EmployeeId.Value, x.EmployeeName,
            x.Kind.ToString(), x.Quantity, x.WorkDate, x.OverPlan, x.Reason, x.Comment, x.Rate, amount, x.IsVoided,
            x.VoidedAt, x.VoidedByName, x.VoidReason, x.CreatedByName, x.CreatedAt);
}
