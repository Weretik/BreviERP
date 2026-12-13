using Telephony.Application.Features.Lines.Queries.GetTelephonyStaff;

namespace Telephony.Api.Endpoints.Lines.GetTelephonyStaff;

internal static class GetTelephonyStaffEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("staff", HandleAsync).WithName("getTelephonyStaff")
            .WithSummary("Staff an internal number can be tied to")
            .WithDescription("«Телефонія Binotel» (TEL-001 R-09), page access:telephony-settings: active users with the " +
                             "Admin or Manager role, by name.")
            .Produces<IReadOnlyList<TelephonyStaffDto>>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.Send(new GetTelephonyStaffQuery(), cancellationToken));
}
