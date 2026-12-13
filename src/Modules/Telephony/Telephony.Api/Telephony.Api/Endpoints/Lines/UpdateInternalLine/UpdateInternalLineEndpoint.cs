using Telephony.Application.Features.Lines.Commands.UpdateInternalLine;

namespace Telephony.Api.Endpoints.Lines.UpdateInternalLine;

internal static class UpdateInternalLineEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("{id:guid}", HandleAsync).WithName("updateInternalLine")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Tie an internal number to another manager")
            .WithDescription("«Телефонія Binotel» (TEL-001 R-09), page access:telephony-settings, action edit.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, UpdateInternalLineRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new UpdateInternalLineCommand(id, request.StaffUserId), cancellationToken))
        .ToNoContentHttpResult();
}
