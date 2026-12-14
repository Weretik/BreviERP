using Microsoft.AspNetCore.RateLimiting;
using Production.Application.Features.Passports.Queries.GetProductionItemPassport;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Passports.GetProductionItemPassport;

/// <summary>The PDF of an item's model passport; the CDN sends no CORS headers, so the Admin reads it here.</summary>
internal static class GetProductionItemPassportEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:int}/items/{itemId:int}/passport", HandleAsync).WithName("getProductionItemPassport")
            .RequireRateLimiting("Upload")
            .WithSummary("The PDF bytes of an item's model passport")
            .WithDescription("Page production-orders. 404 when the model has no passport. Streams the library PDF from the CDN through the API, so the Upload rate limit applies.")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(int id, int itemId, [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductionItemPassportQuery(id, itemId), cancellationToken);
        return result.IsSuccess
            ? Results.File(result.Value.Content, result.Value.ContentType)
            : result.ToHttpResult();
    }
}
