using Telephony.Api.Endpoints.Binotel.ReceiveBinotelWebhook;

namespace Telephony.Api.Endpoints.Binotel;

/// <summary>Called by Binotel only: the «API CALL COMPLETED» webhook, authenticated by the token in its path (TEL-001 D8).</summary>
internal static class BinotelEndpoints
{
    public static IEndpointRouteBuilder MapBinotelEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/telephony/binotel").WithTags("Telephony");
        ReceiveBinotelWebhookEndpoint.Map(group);
        return app;
    }
}
