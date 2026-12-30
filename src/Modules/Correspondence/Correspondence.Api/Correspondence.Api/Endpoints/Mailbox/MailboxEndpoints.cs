using Correspondence.Api.Endpoints.Mailbox.ConnectMyMailbox;
using Correspondence.Api.Endpoints.Mailbox.DisconnectMyMailbox;
using Correspondence.Api.Endpoints.Mailbox.GetMyMailbox;
using Correspondence.Api.Endpoints.Mailbox.MailboxGoogleCallback;

namespace Correspondence.Api.Endpoints.Mailbox;

/// <summary>
/// The signed-in person's own work Gmail (MAIL-001 R-10, R-11): page access:unsorted-letters. Nobody connects, sees or
/// disconnects a mailbox for somebody else.
/// </summary>
internal static class MailboxEndpoints
{
    public static IEndpointRouteBuilder MapMailboxEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/correspondence/mailbox").WithTags("Correspondence")
            .RequireAuthorization(CorrespondenceAccess.Unsorted);
        GetMyMailboxEndpoint.Map(group);
        ConnectMyMailboxEndpoint.Map(group);
        DisconnectMyMailboxEndpoint.Map(group);
        MailboxGoogleCallbackEndpoint.Map(group);
        return app;
    }
}
