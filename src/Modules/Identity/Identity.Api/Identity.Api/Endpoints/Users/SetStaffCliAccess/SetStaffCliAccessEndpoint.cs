using Identity.Application.Features.Users.Commands.SetStaffCliAccess;
using Identity.Application.Security.Policies;

namespace Identity.Api.Endpoints.Users.SetStaffCliAccess;

internal static class SetStaffCliAccessEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("{userId:int}/cli-access", HandleAsync).WithName("setStaffCliAccess")
            .WithSummary("Allow or deny CLI access of a staff account")
            .WithDescription("«Доступ через CLI» on «Користувачі». Director only, session cookie only. A target value: a repeat changes nothing. Turning it off stops the person's tokens at the next call; the director always has CLI access.")
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization(PolicyNames.Director, PolicyNames.CookieSessionOnly);

    private static async Task<IResult> HandleAsync(int userId, SetStaffCliAccessRequest request, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new SetStaffCliAccessCommand(userId, request.Allowed), cancellationToken)).ToNoContentHttpResult();
}

public sealed record SetStaffCliAccessRequest(bool Allowed);
