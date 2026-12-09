using Crm.Api.Access;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm;
using Microsoft.AspNetCore.RateLimiting;

namespace Crm.Api.Endpoints.Tasks.ImportCrmTasksFromKeepinCrm;

/// <summary>«Оновити з KeepinCRM» on «Завдання менеджерам»: temporary, removed with KeepinCRM (TSK-002 D4).</summary>
internal static class ImportCrmTasksFromKeepinCrmEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("keepincrm-import", HandleAsync).WithName("importManagerTasksFromKeepinCrm")
            .RequireRateLimiting("HeavyOperation")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Import manager tasks from KeepinCRM")
            .WithDescription("Page access:manager-tasks, action edit («Оновити з KeepinCRM»; Admin and the director " +
                             "by default). Reads every KeepinCRM task (GET /tasks, 25 a page, paced under KeepinCRM's " +
                             "100 requests a minute) and adds or refreshes manager tasks by the KeepinCRM task id in one " +
                             "save: open tasks and tasks completed in the last 90 days; older completed ones are " +
                             "skipped. A task changed in Brevi since its import is left as it is. The KeepinCRM client " +
                             "links the task to a client of «Клієнти», else to a lead; the responsible and the creator " +
                             "are matched to Brevi managers by e-mail, then by name, else they are whoever pressed the " +
                             "button. A task Brevi refuses is listed in skipped («#id: reason») and the rest is saved. " +
                             "409 while another KeepinCRM import or sync runs (one shared lock for every KeepinCRM " +
                             "reader); 503 when KeepinCRM cannot be read, and then nothing in Brevi changes.")
            .Produces<ImportTasksFromKeepinCrmResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        CrmActorClaims.UserId(user) is { } userId
            ? (await sender.Send(new ImportTasksFromKeepinCrmCommand(userId), cancellationToken)).ToHttpResult()
            : Results.Forbid();
}
