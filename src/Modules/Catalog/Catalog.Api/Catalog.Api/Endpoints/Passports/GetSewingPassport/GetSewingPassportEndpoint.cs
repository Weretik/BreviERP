using Catalog.Application.Features.Product.Queries.GetSewingPassport;
using Catalog.Application.Features.Product.Shared.Passports;

namespace Catalog.Api.Endpoints.Passports.GetSewingPassport;

internal static class GetSewingPassportEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getSewingPassport")
            .WithSummary("The PDF passport of a sewing model")
            .WithDescription("Needs «Товари» view. mediaFileId is null when the model has no passport; missing is true when the library file is gone. contentUrl streams the PDF from the API for pdf.js (needs «Фото» view); publicUrl is the CDN address.")
            .Produces<SewingPassportResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(int id, [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetSewingPassportQuery(id), cancellationToken)).ToHttpResult();
}
