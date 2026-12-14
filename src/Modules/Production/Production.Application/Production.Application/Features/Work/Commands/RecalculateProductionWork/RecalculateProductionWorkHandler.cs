using BuildingBlocks.Domain.Identifiers.Orders;
using Production.Application.Abstractions;
using Production.Application.Features.Orders.Shared;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.Work.Shared;

namespace Production.Application.Features.Work.Commands.RecalculateProductionWork;

public sealed class RecalculateProductionWorkHandler(IProductionDbContext db, IProductionStaffReader staff,
    WorkCards cards, TimeProvider clock) : ICommandHandler<RecalculateProductionWorkCommand, Result<ProductionItemWorkResponse>>
{
    public async ValueTask<Result<ProductionItemWorkResponse>> Handle(RecalculateProductionWorkCommand command,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders.Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == new ProductionOrderId(command.OrderId) && x.DeletedAt == null,
                cancellationToken);
        var item = order?.Items.FirstOrDefault(x => x.Id == new ProductionItemId(command.ItemId));
        if (order is null || item is null) return Result<ProductionItemWorkResponse>.NotFound(OrderMessages.NotFound);
        if (!command.Actor.CanRecalculateWork(order))
            return Result<ProductionItemWorkResponse>.Forbidden(WorkMessages.CannotRecalculate);
        if (item.SewingRate is not > 0) return Result<ProductionItemWorkResponse>.Conflict(WorkMessages.NoRate);
        var rate = item.SewingRate.Value;

        var rows = await db.Work.Where(x => x.ItemId == item.Id && x.VoidedAt == null && x.Rate != rate)
            .ToListAsync(cancellationToken);
        var closed = await cards.ClosedMonthsAsync(rows, cancellationToken);
        var open = rows.Where(x => !closed.Contains(PayrollMonths.Of(x.WorkDate))).ToList();
        if (open.Count > 0)
        {
            var actorName = await OrderActors.NameAsync(staff, command.Actor.UserId, cancellationToken);
            if (actorName is null) return Result<ProductionItemWorkResponse>.Forbidden(WorkMessages.CannotRecalculate);
            var now = clock.GetUtcNow();
            var before = string.Join(", ", open.Select(x => Money(x.Rate)).Distinct());
            foreach (var work in open)
            {
                _ = work.ChangeRate(rate);
                if (!await PayrollMonths.MarkChangedAsync(db, work.WorkDate, actorName, now, cancellationToken))
                    return Result<ProductionItemWorkResponse>.Conflict(PayrollMessages.Closed);
            }

            order.RecordAbout(item.Id, "Роботу перераховано", $"{open.Count} зап. за {before} грн", $"{Money(rate)} грн",
                actorName, now);
            if (await PayrollMonths.SaveAsync(db, cancellationToken) is { IsSuccess: false } saved)
                return Result<ProductionItemWorkResponse>.Conflict([.. saved.Errors]);
        }

        return Result.Success(await cards.BuildAsync(order, item, command.Actor, cancellationToken));
    }

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}
