using Crm.Api.Access;
using Crm.Application.Features.MyDay.Queries.GetMyDay;
using BuildingBlocks.Api.Errors;

namespace Crm.Api.Endpoints.MyDay.GetCrmMyDay;

internal static class GetCrmMyDayEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getCrmMyDay")
            .WithSummary("Get CRM my day")
            .WithDescription("Requires access:my-day (view). «Мій день» of the signed-in user: own open leads never called or due before the end of the Kyiv day (overdue first), own open tasks due before the end of the day or urgent (overdue first, then urgent) with their group `FromManager`, `Crm` or `Own`, and the counts of free leads, overdue items and today's calls.")
            .Produces<MyDayResponse>();

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        if (CrmActorClaims.UserId(user) is not { } userId) return Results.Forbid();
        return (await sender.Send(new GetMyDayQuery(userId), cancellationToken)).ToHttpResult();
    }
}
