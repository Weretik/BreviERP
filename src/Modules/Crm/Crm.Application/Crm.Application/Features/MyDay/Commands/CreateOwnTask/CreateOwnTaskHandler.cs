using BuildingBlocks.Application;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.ValueObjects;
using Crm.Application.Abstractions.Customers;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Features.Tasks.Shared;
using Crm.Application.Features.Tasks.Shared.Building;
using Crm.Application.Features.Tasks.Shared.Mapping;

namespace Crm.Application.Features.MyDay.Commands.CreateOwnTask;

/// <summary>
/// The author and the assignee are the signed-in user; giving a task to somebody else stays «Завдання менеджерам».
/// No request key: a second own task is only a nuisance and the admin locks the button (idempotency rules 1).
/// </summary>
public sealed class CreateOwnTaskHandler(ITaskStore store, ITaskStaffReader staff, ICrmCustomerReader customers,
    TimeProvider clock)
    : ICommandHandler<CreateOwnTaskCommand, Result<TaskDetailResponse>>
{
    private const string ActorUnknown = "Не вдалося визначити користувача.";

    public async ValueTask<Result<TaskDetailResponse>> Handle(CreateOwnTaskCommand command,
        CancellationToken cancellationToken)
    {
        var member = await staff.FindAsync(command.UserId, cancellationToken);
        if (member is null) return Result.Forbidden(ActorUnknown);

        var now = clock.GetUtcNow();
        var self = new ManagerTaskPerson(new UserId(member.UserId), member.Name);
        var input = command.Input;
        var customer = await OwnTaskCustomer.FindAsync(customers, input.CustomerPublicId, cancellationToken);
        if (customer.IsFailure) return customer.Error!.ToResult<TaskDetailResponse>();
        var lead = await store.FindLeadAsync(input.LeadId, cancellationToken);
        if (lead.IsFailure) return lead.Error!.ToResult<TaskDetailResponse>();
        var created = ManagerTask.CreateOwn(input.Title, input.Description, input.DueAt, self, now, customer.Value,
            lead.Value);
        if (created.IsFailure) return created.Error!.ToResult<TaskDetailResponse>();

        store.ManagerTasks.Add(created.Value);
        await store.SaveChangesAsync(cancellationToken);
        return Result.Created(await store.DetailAsync(created.Value, now, cancellationToken));
    }
}
