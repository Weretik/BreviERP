using Catalog.Application.Features.Product.Commands.AttachSewingPassport;
using Catalog.Application.Features.Product.Shared.Passports;

namespace Catalog.Api.Endpoints.Passports.AttachSewingPassport;

internal static class AttachSewingPassportEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("", HandleAsync).WithName("attachSewingPassport")
            .WithSummary("Attaches or replaces the PDF passport of a sewing model")
            .WithDescription("Needs «Товари» edit. The file must be a PDF document of the library (400 otherwise; 409 when it is not in the library). Only a sewing model has a passport (409 for PPE). Repeating it with the same file changes nothing.")
            .Produces<SewingPassportResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(int id, AttachSewingPassportRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new AttachSewingPassportCommand(id, request.MediaFileId), cancellationToken)).ToHttpResult();
}
