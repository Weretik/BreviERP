using Correspondence.Api.Endpoints.Letters.GetCustomerLetters;
using Correspondence.Api.Endpoints.Letters.GetLeadLetters;
using Correspondence.Api.Endpoints.Letters.GetLetter;
using Correspondence.Api.Endpoints.Letters.GetLetterAttachment;

namespace Correspondence.Api.Endpoints.Letters;

/// <summary>«Листування» of the client and lead cards (MAIL-001 R-06, R-07): page access:correspondence, view only.</summary>
internal static class LettersEndpoints
{
    public static IEndpointRouteBuilder MapLetterEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/correspondence").WithTags("Correspondence")
            .RequireAuthorization(CorrespondenceAccess.Letters);
        GetCustomerLettersEndpoint.Map(group);
        GetLeadLettersEndpoint.Map(group);
        GetLetterEndpoint.Map(group);
        GetLetterAttachmentEndpoint.Map(group);
        return app;
    }
}
