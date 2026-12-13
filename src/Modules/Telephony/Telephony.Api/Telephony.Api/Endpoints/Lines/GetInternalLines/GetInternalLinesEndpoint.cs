using Telephony.Application.Features.Lines.Queries.GetInternalLines;

namespace Telephony.Api.Endpoints.Lines.GetInternalLines;

internal static class GetInternalLinesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getInternalLines")
            .WithSummary("Internal numbers of managers and numbers seen without one")
            .WithDescription("«Телефонія Binotel» (TEL-001 R-09), page access:telephony-settings: each mapping with its " +
                             "call count and the employee name Binotel sent last, and the numbers seen in calls that no " +
                             "staff member is tied to.")
            .Produces<InternalLinesDto>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.Send(new GetInternalLinesQuery(), cancellationToken));
}
