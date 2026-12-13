using Telephony.Api.Endpoints.Lines.CreateInternalLine;
using Telephony.Api.Endpoints.Lines.DeleteInternalLine;
using Telephony.Api.Endpoints.Lines.GetInternalLines;
using Telephony.Api.Endpoints.Lines.GetTelephonyStaff;
using Telephony.Api.Endpoints.Lines.UpdateInternalLine;

namespace Telephony.Api.Endpoints.Lines;

/// <summary>«Телефонія Binotel»: internal numbers of managers (TEL-001 R-09), page access:telephony-settings.</summary>
internal static class LinesEndpoints
{
    public static IEndpointRouteBuilder MapLineEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/telephony/lines").WithTags("Telephony")
            .RequireAuthorization(TelephonyAccess.Settings);
        GetInternalLinesEndpoint.Map(group);
        GetTelephonyStaffEndpoint.Map(group);
        CreateInternalLineEndpoint.Map(group);
        UpdateInternalLineEndpoint.Map(group);
        DeleteInternalLineEndpoint.Map(group);
        return app;
    }
}
