using Counterparties.Application.Features.Customers.Queries.GetCustomerFileContent;
using Microsoft.AspNetCore.RateLimiting;

namespace Counterparties.Api.Endpoints.Customers.GetCustomerFileContent;

/// <summary>Opens or downloads a client file (CP-003 R-09). Streams bytes, so policy <c>Upload</c>.</summary>
internal static class GetCustomerFileContentEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("{fileId:guid}/content", HandleAsync)
            .WithSummary("Open or download a customer file")
            .WithDescription("Every staff member with access to «Контрагенти». Up to 20 MB the bytes come through the API with the file's own name (a PDF or picture opens in the browser, anything else downloads); a bigger file is a redirect to its CDN address. A deleted file or a file of another client is 404.")
            .RequireRateLimiting("Upload")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .Produces(StatusCodes.Status302Found)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, Guid fileId, [FromQuery] bool? download,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerFileContentQuery(customerId, fileId), cancellationToken);
        if (!result.IsSuccess) return result.ToHttpResult();
        var file = result.Value;
        if (file.RedirectUrl is { } url) return Results.Redirect(url);
        return file.Inline && download != true
            ? Results.File(file.Content!, file.ContentType, enableRangeProcessing: false, fileDownloadName: null)
            : Results.File(file.Content!, file.ContentType, file.Name);
    }
}
