using BuildingBlocks.Application;
using Crm.Domain.Tasks;
using Crm.Application.Features.Tasks.Shared;
using Crm.Application.Features.Tasks.Shared.Access;
using Crm.Application.Features.Tasks.Shared.Building;
using Crm.Application.Features.Tasks.Shared.Mapping;
using Crm.Application.Features.Tasks.Shared.Persistence;
using Crm.Application.Abstractions.Tasks;

using Crm.Application.Abstractions.Customers;

namespace Crm.Application.Features.Tasks.Commands.CreateTask;

public sealed class CreateTaskHandler(ITaskStore store, ITaskStaffReader staff, ICrmCustomerReader customers,
    TimeProvider clock)
    : ICommandHandler<CreateTaskCommand, Result<TaskDetailResponse>>
{
    public async ValueTask<Result<TaskDetailResponse>> Handle(CreateTaskCommand command,
        CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin) return Result.Forbidden(TaskMessages.AdminOnly);
        var author = await staff.PersonAsync(command.Actor, cancellationToken);
        if (author is null) return Result.Forbidden(TaskMessages.ActorUnknown);

        var draft = await staff.ResolveAsync(customers, command.Input, cancellationToken);
        if (!draft.IsSuccess) return draft.Map(_ => default(TaskDetailResponse)!);

        var lead = await store.FindLeadAsync(command.Input.LeadId, cancellationToken);
        if (lead.IsFailure) return lead.Error!.ToResult<TaskDetailResponse>();

        var now = clock.GetUtcNow();
        var task = ManagerTask.Create(draft.Value with { LeadId = lead.Value }, author, now);
        store.ManagerTasks.Add(task);
        await store.SaveChangesAsync(cancellationToken);
        return Result.Created(await store.DetailAsync(task, now, cancellationToken));
    }
}
