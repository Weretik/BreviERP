using Crm.Api.Access;
using Crm.Application.Features.MyDay.Queries.GetMyDay;
using BuildingBlocks.Api.Errors;

namespace Crm.Api.Endpoints.MyDay.GetCrmMyDay;

internal static class GetCrmMyDayEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getCrmMyDay")
            .WithSummary("Get CRM my day")
            .WithDescription("Requires access:my-day (view). «Мій день» of the signed-in user: own open leads never called or due before the end of the Kyiv day (overdue first), own open tasks due before the end of the day or urgent (overdue first, then urgent) with their group `FromManager`, `Crm` or `Own`, and the counts of free leads, overdue items and today's calls. With `date` (a Kyiv day, правка 74): `tasks` are all own tasks due that day, done ones last, `overdueTasks` are own open tasks of other days past their due time, and `leads` of a day other than today are those with the next contact on it.")
            .Produces<MyDayResponse>();

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, [FromServices] ISender sender,
        DateOnly? date = null, CancellationToken cancellationToken = default)
    {
        if (CrmActorClaims.UserId(user) is not { } userId) return Results.Forbid();
        return (await sender.Send(new GetMyDayQuery(userId, date), cancellationToken)).ToHttpResult();
    }
}
