using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Tasks;
using Crm.Application.Features.Tasks.Shared;
using Crm.Application.Features.Tasks.Shared.Access;
using Crm.Application.Features.Tasks.Shared.Persistence;
using Crm.Application.Abstractions.Customers;
using Crm.Application.Abstractions.Tasks;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Application.Features.Tasks.Shared.Building;

/// <summary>
/// Turns the side panel into a domain draft: a new assignee must be an active Manager, the client must exist. An edited
/// task keeps the assignee it already has, also one who is not a Manager (an own task of a director) or is blocked.
/// </summary>
internal static class TaskDraftResolver
{
    public static async Task<Result<ManagerTaskDraft>> ResolveAsync(this ITaskStaffReader staff, ICrmCustomerReader customers,
        SaveTaskInput input, CancellationToken cancellationToken, ManagerTask? edited = null)
    {
        var assignee = await staff.AssigneeAsync(input.AssigneeUserId, edited, cancellationToken);
        if (assignee is null) return Result.Invalid(new ValidationError(TaskMessages.AssigneeNotFound));

        string? customerName = null;
        if (input.CustomerPublicId is { } customerId)
        {
            customerName = (await customers.FindActiveAsync(customerId, cancellationToken))?.Name;
            if (customerName is null) return Result.Invalid(new ValidationError(TaskMessages.CustomerNotFound));
        }

        return new ManagerTaskDraft(input.Title, input.Description, assignee,
            input.DueAt, input.IsUrgent, input.CustomerPublicId, customerName,
            (input.Steps ?? []).Select(x => new ManagerTaskStepDraft(x.Text, x.IsDone)).ToArray());
    }

    private static async Task<ManagerTaskPerson?> AssigneeAsync(this ITaskStaffReader staff, int userId,
        ManagerTask? edited, CancellationToken cancellationToken)
    {
        if (await staff.FindAssigneeAsync(userId, cancellationToken) is { } manager)
            return new ManagerTaskPerson(new UserId(manager.UserId), manager.Name);
        return edited?.AssigneeUserId == new UserId(userId)
            ? new ManagerTaskPerson(edited.AssigneeUserId, edited.AssigneeName)
            : null;
    }

    /// <summary>The actor as history shows them.</summary>
    public static async Task<ManagerTaskPerson?> PersonAsync(this ITaskStaffReader staff, TaskActor actor,
        CancellationToken cancellationToken) =>
        await staff.FindAsync(actor.UserId, cancellationToken) is { } member
            ? new ManagerTaskPerson(new UserId(member.UserId), member.Name)
            : null;
}
