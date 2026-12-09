using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Tasks;
using Crm.Application.Features.Tasks.Shared;
using Crm.Application.Features.Tasks.Shared.Access;
using Crm.Application.Features.Tasks.Shared.Persistence;
using Crm.Application.Abstractions.Customers;
using Crm.Application.Abstractions.Tasks;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.Tasks.Shared.Building;

/// <summary>Turns the side panel into a domain draft: the assignee must be an active Manager, the client must exist.</summary>
internal static class TaskDraftResolver
{
    public static async Task<Result<ManagerTaskDraft>> ResolveAsync(this ITaskStaffReader staff, ICrmCustomerReader customers,
        SaveTaskInput input, CancellationToken cancellationToken)
    {
        var assignee = await staff.FindAssigneeAsync(input.AssigneeUserId, cancellationToken);
        if (assignee is null) return Result.Invalid(new ValidationError(TaskMessages.AssigneeNotFound));

        string? customerName = null;
        if (input.CustomerPublicId is { } customerId)
        {
            customerName = (await customers.FindActiveAsync(customerId, cancellationToken))?.Name;
            if (customerName is null) return Result.Invalid(new ValidationError(TaskMessages.CustomerNotFound));
        }

        return new ManagerTaskDraft(input.Title, input.Description, new ManagerTaskPerson(new UserId(assignee.UserId), assignee.Name),
            input.DueAt, input.IsUrgent, input.CustomerPublicId, customerName,
            (input.Steps ?? []).Select(x => new ManagerTaskStepDraft(x.Text, x.IsDone)).ToArray());
    }

    /// <summary>The actor as history shows them.</summary>
    public static async Task<ManagerTaskPerson?> PersonAsync(this ITaskStaffReader staff, TaskActor actor,
        CancellationToken cancellationToken) =>
        await staff.FindAsync(actor.UserId, cancellationToken) is { } member
            ? new ManagerTaskPerson(new UserId(member.UserId), member.Name)
            : null;
}
