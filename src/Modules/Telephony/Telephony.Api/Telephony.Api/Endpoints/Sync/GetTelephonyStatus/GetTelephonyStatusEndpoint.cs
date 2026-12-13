using Telephony.Application.Features.Sync.Queries.GetTelephonyStatus;

namespace Telephony.Api.Endpoints.Sync.GetTelephonyStatus;

internal static class GetTelephonyStatusEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getTelephonyStatus")
            .WithSummary("Binotel connection and how far calls are loaded")
            .WithDescription("«Телефонія Binotel» (TEL-001 R-10), page access:telephony-settings: whether key, secret " +
                             "and webhook token are set (never their values), up to when recent calls are loaded, how " +
                             "far back the history reached, the last run and its error, and the number of calls.")
            .Produces<TelephonyStatusDto>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.Send(new GetTelephonyStatusQuery(), cancellationToken));
}
