using Media.Application.Features.Files.Queries.GetMediaFile;
using Media.Application.Features.Files.Shared;
using BuildingBlocks.Api.Errors;
using Microsoft.AspNetCore.Authorization;

namespace Media.Api.Endpoints.Files.GetMediaFile;

internal static class GetMediaFileEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:int}", HandleAsync).WithName("getMediaFile")
            .WithSummary("One photo and the places that use it")
            .WithDescription("A document needs page media or model-passports; a photo needs page media.")
            .Produces<MediaFileDetailResponse>().ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> HandleAsync(int id, ClaimsPrincipal user, [FromServices] ISender sender,
        [FromServices] IAuthorizationService authorization, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetMediaFileQuery(id), cancellationToken);
        if (result.IsSuccess && result.Value.File.Kind != MediaFileKindNames.Document
            && !await authorization.SeesPhotosAsync(user)) return Results.Forbid();
        return result.ToHttpResult();
    }
}
