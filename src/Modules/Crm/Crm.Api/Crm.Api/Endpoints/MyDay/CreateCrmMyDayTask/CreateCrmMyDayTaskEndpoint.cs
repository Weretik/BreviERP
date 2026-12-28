using Crm.Api.Access;
using Crm.Application.Features.MyDay.Commands.CreateOwnTask;
using Crm.Application.Features.Tasks.Shared;
using BuildingBlocks.Api.Errors;

namespace Crm.Api.Endpoints.MyDay.CreateCrmMyDayTask;

internal static class CreateCrmMyDayTaskEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("tasks", HandleAsync).WithName("createCrmMyDayTask")
            .WithSummary("Create CRM my day task")
            .WithDescription("Requires access:my-day (edit). «Моє завдання»: a task whose author and assignee are the signed-in user, optionally about a client card (`customerPublicId`, правка 19.12 п.54) or a lead (`leadId`, правка 74); it shows in «Мої завдання» and in «Мій день» as `Own`. Giving tasks to others stays «Завдання менеджерам».")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<TaskDetailResponse>(StatusCodes.Status201Created);

    private static async Task<IResult> HandleAsync(CreateOwnTaskInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        if (CrmActorClaims.UserId(user) is not { } userId) return Results.Forbid();
        var result = await sender.Send(new CreateOwnTaskCommand(userId, input), cancellationToken);
        return result.IsSuccess
            ? Results.CreatedAtRoute("getCrmTask", new { id = result.Value.Id }, result.Value)
            : result.ToHttpResult();
    }
}
