using Microsoft.Extensions.Logging;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Application.Features.Calls.Commands.RecordBinotelCall;
using Telephony.Application.Features.Calls.Shared.Binotel;

namespace Telephony.Api.Endpoints.Binotel.ReceiveBinotelWebhook;

/// <summary>
/// Binotel's «API CALL COMPLETED» (TEL-001 R-03). The token in the path is the authentication, then the optional company
/// and address checks (D8). Other request types («apiCallSettings») get an empty answer, so Binotel routes the call as
/// usual. The token is never logged.
/// </summary>
internal static class ReceiveBinotelWebhookEndpoint
{
    public const string CallCompleted = "apiCallCompleted";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("webhook/{token}", HandleAsync).WithName("receiveBinotelWebhook")
            .AllowAnonymous().ExcludeFromDescription();

    private static async Task<IResult> HandleAsync(string token, HttpRequest request,
        [FromServices] IBinotelSettings settings, [FromServices] ISender sender,
        [FromServices] ILoggerFactory loggers, CancellationToken cancellationToken)
    {
        if (!settings.WebhookConfigured) return Results.NotFound();
        if (!settings.WebhookTokenMatches(token)) return Results.Unauthorized();
        if (!settings.AddressAllowed(request.HttpContext.Connection.RemoteIpAddress?.ToString()))
            return Results.Unauthorized();

        var body = await BinotelWebhookBody.ReadAsync(request, cancellationToken);
        if (body is null) return ApiProblems.BadRequest("Binotel: незрозуміле тіло запиту.");
        if (!string.Equals(body.Text("requestType"), CallCompleted, StringComparison.OrdinalIgnoreCase))
            return Results.Ok(new { });

        var read = BinotelCallReader.Read(body.Under("callDetails"));
        if (!settings.CompanyAllowed(read.CompanyId)) return Results.Unauthorized();
        var logger = loggers.CreateLogger(typeof(ReceiveBinotelWebhookEndpoint));
        if (read.Facts is not { } facts)
        {
            logger.LogWarning("Binotel webhook call refused: {Reason}", read.Error);
            return ApiProblems.BadRequest(read.Error!);
        }

        var result = await sender.Send(new RecordBinotelCallCommand(facts), cancellationToken);
        if (!result.IsSuccess)
            logger.LogWarning("Binotel webhook call {BinotelCallId} refused: {Reasons}", facts.BinotelCallId,
                string.Join("; ", result.ValidationErrors.Select(x => x.ErrorMessage)));
        return result.IsSuccess ? Results.Ok(new { }) : result.ToHttpResult();
    }
}
