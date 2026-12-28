using Crm.Application.Features.Tasks.Shared;
using Crm.Api.Access;
using Crm.Application.Features.Tasks.Queries.GetTasks;
using BuildingBlocks.Api.Errors;

namespace Crm.Api.Endpoints.Tasks.GetCrmTasks;

/// <param name="filter">`Open` (default), `Overdue`, `Urgent`, `New`, `InProgress` or `Done`.</param>
internal static class GetCrmTasksEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getCrmTasks")
            .WithSummary("A page of tasks")
            .WithDescription("A page of tasks. Not done: overdue first, then urgent, then by due time. `Done`: newest completion first. Search matches the number («ЗД-0142», «142»), title, client and manager name. `customerPublicId` and `leadId` keep the tasks of one client or lead card.")
            .Produces<TaskPageResponse>();

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user,
        [FromServices] IAuthorizationService authorization, [FromServices] ISender sender,
        string? search = null, string? filter = null, int? assigneeUserId = null, int page = 1, int pageSize = 25,
        Guid? customerPublicId = null, DateOnly? from = null, DateOnly? to = null, long? leadId = null,
        CancellationToken cancellationToken = default)
    {
        var actor = await TaskActorClaims.ReadAsync(user, authorization);
        if (actor is null) return Results.Forbid();
        return (await sender.Send(
            new GetTasksQuery(actor, search, filter, assigneeUserId, page, pageSize, customerPublicId, from, to, leadId),
                cancellationToken)).ToHttpResult();
    }
}
