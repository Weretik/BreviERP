using BuildingBlocks.Domain;
using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain.Identifiers.Orders;
using Production.Domain.Staff;
using Production.Domain.Orders.ValueObjects;
using Production.Application.Abstractions;
using Production.Domain.Work;
using Production.Application.Features.Orders.Shared;
using Production.Application.Features.Payroll.Shared;
using Production.Application.Features.Work.Shared;
using BuildingBlocks.Application;

namespace Production.Application.Features.Work.Commands.CreateProductionWork;

public sealed class CreateProductionWorkHandler(IProductionDbContext db, IProductionStaffReader staff,
    WorkCards cards, TimeProvider clock) : ICommandHandler<CreateProductionWorkCommand, Result<ProductionItemWorkResponse>>
{
    public async ValueTask<Result<ProductionItemWorkResponse>> Handle(CreateProductionWorkCommand command,
        CancellationToken cancellationToken)
    {
        var input = command.Input;
        var request = RequestKeys.Of(input.RequestId, command with { Input = input with { RequestId = null } });
        var order = await db.Orders.Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == new ProductionOrderId(command.OrderId) && x.DeletedAt == null, cancellationToken);
        var item = order?.Items.FirstOrDefault(x => x.Id == new ProductionItemId(command.ItemId));
        if (order is null || item is null) return Result<ProductionItemWorkResponse>.NotFound(OrderMessages.NotFound);
        if (!command.Actor.CanRecordWork(order)) return Result<ProductionItemWorkResponse>.Forbidden(WorkMessages.CannotRecord);
        if (await RepeatOfAsync(request, cancellationToken) is { } same)
            return same
                ? Result.Success(await cards.BuildAsync(order, item, command.Actor, cancellationToken))
                : RequestKeys.Conflict<ProductionItemWorkResponse>();
        if (item.SewingRate is not > 0) return Invalid(nameof(input.Kind), WorkMessages.NoRate);
        if (input.WorkDate > WorkshopDay.Today(clock)) return Invalid(nameof(input.WorkDate), WorkMessages.FutureDate);
        if (await PayrollMonths.IsClosedAsync(db, input.WorkDate, cancellationToken))
            return Result<ProductionItemWorkResponse>.Conflict(PayrollMessages.Closed);
        var employee = await db.Employees.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == new WorkshopEmployeeId(input.EmployeeId) && x.IsActive, cancellationToken);
        if (employee is null) return Invalid(nameof(input.EmployeeId), WorkMessages.EmployeeNotFound);
        var kind = Enum.Parse<ProductionWorkKind>(input.Kind);
        var actorName = await OrderActors.NameAsync(staff, command.Actor.UserId, cancellationToken);
        if (actorName is null) return Result<ProductionItemWorkResponse>.Forbidden(WorkMessages.CannotRecord);
        var now = clock.GetUtcNow();
        var done = (await cards.DoneAsync([item.Id], cancellationToken))[item.Id];
        var work = order.RecordWork(item.Id, done, new WorkEntry(employee.Id, employee.FullName, kind, input.Quantity,
            input.WorkDate, input.OverPlan, input.Reason, input.Comment), actorName, now, request);
        if (work.IsFailure) return work.Error!.ToResult<ProductionItemWorkResponse>();
        if (!await PayrollMonths.MarkChangedAsync(db, input.WorkDate, actorName, now, cancellationToken))
            return Result<ProductionItemWorkResponse>.Conflict(PayrollMessages.Closed);
        db.Work.Add(work.Value);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            // The same press arrived twice at once: the other request saved this work. Otherwise someone else recorded
            // work of this order or changed the payroll month first, so what is left has to be read again.
            if (await RepeatOfAsync(request, cancellationToken) is not { } savedSame)
                return Result<ProductionItemWorkResponse>.Conflict(WorkMessages.Raced);
            if (!savedSame) return RequestKeys.Conflict<ProductionItemWorkResponse>();
        }

        return Result.Success(await cards.BuildAsync(order, item, command.Actor, cancellationToken));
    }

    /// <summary>Null when this request saved nothing yet; else whether the saved work came from the same data.</summary>
    private async Task<bool?> RepeatOfAsync(RequestKey? request, CancellationToken cancellationToken) =>
        request is { } key
            ? RequestKeys.Same(key, await db.Work.AsNoTracking().Where(x => x.RequestId == key.Id)
                .Select(x => new RequestKeys.Saved(x.RequestHash)).SingleOrDefaultAsync(cancellationToken))
            : null;

    private static Result<ProductionItemWorkResponse> Invalid(string field, string message) =>
        Result<ProductionItemWorkResponse>.Invalid(new ValidationError($"Input.{field}", message));
}
