using Telephony.Application.Features.Calls.Queries.GetCallRecording;

namespace Telephony.Api.Endpoints.Calls.GetCallRecording;

internal static class GetCallRecordingEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("calls/{id:guid}/recording", HandleAsync).WithName("getCallRecording")
            .WithSummary("A fresh link to a call recording")
            .WithDescription("«Слухати» on the client card tab «Дзвінки» (TEL-001 R-08), page access:calls. Asks Binotel " +
                             "for the recording link at this moment (its links expire). 409 when the call has no " +
                             "recording; 503 when Binotel is not connected or fails.")
            .Produces<CallRecordingDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetCallRecordingQuery(id), cancellationToken)).ToHttpResult();
}
