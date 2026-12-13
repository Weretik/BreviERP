using Telephony.Api.Endpoints.Calls.GetCallRecording;
using Telephony.Api.Endpoints.Calls.GetCustomerCalls;

namespace Telephony.Api.Endpoints.Calls;

/// <summary>«Дзвінки» of the client card (TEL-001 R-06, R-08): page access:calls, view only.</summary>
internal static class CallsEndpoints
{
    public static IEndpointRouteBuilder MapCallEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/telephony").WithTags("Telephony").RequireAuthorization(TelephonyAccess.Calls);
        GetCustomerCallsEndpoint.Map(group);
        GetCallRecordingEndpoint.Map(group);
        return app;
    }
}
