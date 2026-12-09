using Microsoft.AspNetCore.RateLimiting;
using Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;

namespace Catalog.Api.Endpoints.Passports.AutoLinkSewingPassports;

internal static class AutoLinkSewingPassportsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("auto-link", HandleAsync).WithName("autoLinkSewingPassports").RequireRateLimiting("HeavyOperation")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Links PDF passports to sewing models by the article numbers in their names")
            .WithDescription("Needs «Товари» edit. Every run of 3–6 digits in a file name is a site article (sale SKU of a fabric variant), so «ВЕРДЕ 246-247 — паспорт моделі.pdf» finds the model selling 246 and 247. Per file: status linked, alreadyLinked or notMatched with reason noArticleNumbers, articlesNotFound, articlesOfDifferentModels, modelHasOtherPassport, notADocument or fileNotFound. Without replaceExisting a model with another passport keeps it; two files for one model: the first wins. A repeat changes nothing.")
            .Produces<PassportLinkReport>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static async Task<IResult> HandleAsync(AutoLinkSewingPassportsRequest request, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new AutoLinkSewingPassportsCommand(
            (request.Files ?? []).Select(x => x is null ? null! : new PassportFileInput(x.MediaFileId, x.FileName)).ToList(),
            request.ReplaceExisting), cancellationToken)).ToHttpResult();
}
