using Crm.Api.Access;
using Crm.Application.Features.MyDay.Commands.EditOwnTask;
using Crm.Application.Features.Tasks.Shared;
using BuildingBlocks.Api.Errors;

namespace Crm.Api.Endpoints.MyDay.EditCrmMyDayTask;

internal static class EditCrmMyDayTaskEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("tasks/{id:long}", HandleAsync).WithName("editCrmMyDayTask")
            .WithSummary("Edit own CRM task")
            .WithDescription("Requires access:my-day (edit). «Редагувати» a task whose author and assignee are the signed-in user (client card, правка 19.12 п.54): title, description, due time and client; the lead, urgency, steps and status stay. 403 for a task given by somebody else, 409 for a stale `version`.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<TaskDetailResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(long id, EditOwnTaskInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        if (CrmActorClaims.UserId(user) is not { } userId) return Results.Forbid();
        return (await sender.Send(new EditOwnTaskCommand(userId, id, input), cancellationToken)).ToHttpResult();
    }
}
