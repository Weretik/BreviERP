using BuildingBlocks.Application;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads.Errors;
using Crm.Domain.Leads.ValueObjects;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Application.Features.Leads.Shared.Calling;
using Crm.Application.Features.Leads.Shared.Persistence;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Abstractions.Tasks;

namespace Crm.Application.Features.Leads.Commands.AssignLeadOwner;

/// <summary>
/// The root decides who may do what (<see cref="Domain.Leads.Lead.AssignOwner"/>). A new owner must be an active Manager
/// or the actor himself. When the owner changes, the open «Подзвонити» task of the former owner is deleted (R-08, R-14).
/// </summary>
public sealed class AssignLeadOwnerHandler(ILeadStore store, ITaskStaffReader staff, TimeProvider clock)
    : ICommandHandler<AssignLeadOwnerCommand, Result<LeadDetailResponse>>
{
    public async ValueTask<Result<LeadDetailResponse>> Handle(AssignLeadOwnerCommand command,
        CancellationToken cancellationToken)
    {
        var lead = await store.LoadAsync(command.Id, cancellationToken);
        if (lead is null) return Result.NotFound(LeadMessages.NotFound);
        if (lead.Version != command.Input.Version) return Result.Conflict(LeadMessages.Stale);

        var actor = await staff.FindAsync(command.Actor.UserId, cancellationToken);
        if (actor is null) return Result.Forbidden(LeadMessages.ActorUnknown);
        var by = new LeadPerson(new UserId(actor.UserId), actor.Name);

        LeadPerson? owner = null;
        if (command.Input.OwnerUserId is { } ownerId)
        {
            var member = ownerId == actor.UserId ? actor : await staff.FindAssigneeAsync(ownerId, cancellationToken);
            if (member is null) return LeadErrors.ManagerNotFound().ToResult<LeadDetailResponse>();
            owner = new LeadPerson(new UserId(member.UserId), member.Name);
        }

        var before = lead.OwnerUserId;
        var now = clock.GetUtcNow();
        var assigned = lead.AssignOwner(owner, by, command.Actor.IsAdmin, now);
        if (assigned.IsFailure) return assigned.Error!.ToResult<LeadDetailResponse>();
        if (lead.OwnerUserId != before)
            store.ManagerTasks.RemoveRange(await store.OpenCallTasksAsync(lead.Id.Value, cancellationToken));

        return await store.TrySaveAsync(cancellationToken)
            ? Result.Success(await store.DetailAsync(lead, now, cancellationToken))
            : Result.Conflict(LeadMessages.Stale);
    }
}
