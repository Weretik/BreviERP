using BuildingBlocks.Application;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Customers;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Features.Tasks.Shared;
using Crm.Application.Features.Tasks.Shared.Building;
using Crm.Application.Features.Tasks.Shared.Mapping;
using Crm.Application.Features.Tasks.Shared.Persistence;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.MyDay.Commands.EditOwnTask;

/// <summary>
/// Changes an own task through its root, which refuses a task given by somebody else; a stale version is a conflict
/// (TSK-001 R-12). No request key: the same edit twice leaves the same task.
/// </summary>
public sealed class EditOwnTaskHandler(ITaskStore store, ITaskStaffReader staff, ICrmCustomerReader customers,
    TimeProvider clock) : ICommandHandler<EditOwnTaskCommand, Result<TaskDetailResponse>>
{
    private const string NotFound = "Завдання не знайдено.";
    private const string Stale = "Завдання змінили в іншому вікні. Оновіть сторінку.";
    private const string ActorUnknown = "Не вдалося визначити користувача.";

    public async ValueTask<Result<TaskDetailResponse>> Handle(EditOwnTaskCommand command,
        CancellationToken cancellationToken)
    {
        var member = await staff.FindAsync(command.UserId, cancellationToken);
        if (member is null) return Result.Forbidden(ActorUnknown);
        var task = await store.LoadAsync(command.Id, cancellationToken);
        if (task is null || task.AssigneeUserId != new UserId(member.UserId)) return Result.NotFound(NotFound);
        if (task.Version != command.Input.Version) return Result.Conflict(Stale);

        var input = command.Input;
        var customer = await OwnTaskCustomer.FindAsync(customers, input.CustomerPublicId, cancellationToken);
        if (customer.IsFailure) return customer.Error!.ToResult<TaskDetailResponse>();
        var now = clock.GetUtcNow();
        var self = new ManagerTaskPerson(new UserId(member.UserId), member.Name);
        var edited = task.EditOwn(input.Title, input.Description, input.DueAt, customer.Value, self, now);
        if (edited.IsFailure) return edited.Error!.ToResult<TaskDetailResponse>();
        return await store.TrySaveAsync(cancellationToken)
            ? Result.Success(await store.DetailAsync(task, now, cancellationToken))
            : Result.Conflict(Stale);
    }
}
