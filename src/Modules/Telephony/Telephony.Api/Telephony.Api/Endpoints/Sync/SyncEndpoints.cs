using Telephony.Api.Endpoints.Sync.GetTelephonyStatus;

namespace Telephony.Api.Endpoints.Sync;

/// <summary>«Телефонія Binotel»: the connection and loading status (TEL-001 R-10), page access:telephony-settings.</summary>
internal static class SyncEndpoints
{
    public static IEndpointRouteBuilder MapSyncEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/telephony/status").WithTags("Telephony")
            .RequireAuthorization(TelephonyAccess.Settings);
        GetTelephonyStatusEndpoint.Map(group);
        return app;
    }
}
