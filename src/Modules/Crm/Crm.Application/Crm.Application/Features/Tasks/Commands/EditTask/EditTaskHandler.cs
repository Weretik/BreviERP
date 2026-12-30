using BuildingBlocks.Application;
using Crm.Application.Features.Tasks.Shared;
using Crm.Application.Features.Tasks.Shared.Access;
using Crm.Application.Features.Tasks.Shared.Building;
using Crm.Application.Features.Tasks.Shared.Mapping;
using Crm.Application.Features.Tasks.Shared.Persistence;
using Crm.Application.Abstractions.Tasks;

using Crm.Application.Abstractions.Customers;

namespace Crm.Application.Features.Tasks.Commands.EditTask;

public sealed class EditTaskHandler(ITaskStore store, ITaskStaffReader staff, ICrmCustomerReader customers,
    TimeProvider clock)
    : ICommandHandler<EditTaskCommand, Result<TaskDetailResponse>>
{
    public async ValueTask<Result<TaskDetailResponse>> Handle(EditTaskCommand command,
        CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin) return Result.Forbidden(TaskMessages.AdminOnly);
        var task = await store.LoadAsync(command.Id, cancellationToken);
        if (task is null) return Result.NotFound(TaskMessages.NotFound);
        if (task.Version != command.Input.Version) return Result.Conflict(TaskMessages.Stale);

        var by = await staff.PersonAsync(command.Actor, cancellationToken);
        if (by is null) return Result.Forbidden(TaskMessages.ActorUnknown);
        var draft = await staff.ResolveAsync(customers, command.Input, cancellationToken, task);
        if (!draft.IsSuccess) return draft.Map(_ => default(TaskDetailResponse)!);

        var lead = await store.FindLeadAsync(command.Input.LeadId, cancellationToken);
        if (lead.IsFailure) return lead.Error!.ToResult<TaskDetailResponse>();

        var now = clock.GetUtcNow();
        task.Edit(draft.Value with { LeadId = command.Input.ClearLead ? null : lead.Value ?? task.LeadId }, by, now);
        return await store.TrySaveAsync(cancellationToken)
            ? Result.Success(await store.DetailAsync(task, now, cancellationToken))
            : Result.Conflict(TaskMessages.Stale);
    }
}
