using Correspondence.Api.Endpoints.Unsorted.AttachLetter;
using Correspondence.Api.Endpoints.Unsorted.GetUnsortedLetter;
using Correspondence.Api.Endpoints.Unsorted.GetUnsortedLetterAttachment;
using Correspondence.Api.Endpoints.Unsorted.GetUnsortedLetters;
using Correspondence.Api.Endpoints.Unsorted.HideLetters;
using Correspondence.Api.Endpoints.Unsorted.ReturnLetters;

namespace Correspondence.Api.Endpoints.Unsorted;

/// <summary>
/// «Нерозібрані листи» (MAIL-001 R-08, R-09): page access:unsorted-letters. Every request works only with letters of the
/// signed-in person's own mailbox, also for an administrator.
/// </summary>
internal static class UnsortedLettersEndpoints
{
    public static IEndpointRouteBuilder MapUnsortedLetterEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/correspondence/unsorted").WithTags("Correspondence")
            .RequireAuthorization(CorrespondenceAccess.Unsorted);
        GetUnsortedLettersEndpoint.Map(group);
        GetUnsortedLetterEndpoint.Map(group);
        GetUnsortedLetterAttachmentEndpoint.Map(group);
        AttachLetterEndpoint.Map(group);
        HideLettersEndpoint.Map(group);
        ReturnLettersEndpoint.Map(group);
        return app;
    }
}
