using Telephony.Application.Features.Lines.Commands.CreateInternalLine;

namespace Telephony.Api.Endpoints.Lines.CreateInternalLine;

internal static class CreateInternalLineEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync).WithName("createInternalLine")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Tie an internal number to a manager")
            .WithDescription("«Телефонія Binotel» (TEL-001 R-09), page access:telephony-settings, action edit. The " +
                             "number is unique (409 when already tied); the staff member must be an active user.")
            .Produces<CreateInternalLineResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(CreateInternalLineRequest request, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new CreateInternalLineCommand(request.Number, request.StaffUserId), cancellationToken))
        .ToHttpResult();
}
