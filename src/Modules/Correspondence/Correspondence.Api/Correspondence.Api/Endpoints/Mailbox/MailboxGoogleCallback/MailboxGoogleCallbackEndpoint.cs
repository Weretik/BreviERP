using Correspondence.Application.Features.Mailboxes.Commands.CompleteMailboxConnect;

namespace Correspondence.Api.Endpoints.Mailbox.MailboxGoogleCallback;

/// <summary>
/// Google returns the browser here (MAIL-001 R-11). Anonymous, so an expired session lands in the admin instead of an
/// error page; the handler requires the signed state and the same signed-in person.
/// </summary>
internal static class MailboxGoogleCallbackEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("google-callback", HandleAsync).WithName("mailboxGoogleCallback")
            .WithSummary("Google's return from the consent page")
            .WithDescription("Called by Google through the browser, not by the admin. Saves the mailbox and redirects to «Нерозібрані листи».")
            .Produces(StatusCodes.Status302Found)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .AllowAnonymous().RequireRateLimiting("PublicRead");

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, HttpResponse response,
        [FromServices] ISender sender, CancellationToken cancellationToken, string? code = null, string? state = null,
        string? error = null)
    {
        var result = await sender.Send(new CompleteMailboxConnectCommand(code, state, error, StaffClaims.Id(user)),
            cancellationToken);
        response.Headers.CacheControl = "no-store";
        return result.IsSuccess ? Results.Redirect(result.Value) : result.ToHttpResult();
    }
}
