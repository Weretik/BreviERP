using Media.Api.Endpoints.Files.DeleteMediaFile;
using Media.Api.Endpoints.Files.GetMediaFile;
using Media.Api.Endpoints.Files.GetMediaFileContent;
using Media.Api.Endpoints.Files.MoveMediaFiles;
using Media.Api.Endpoints.Files.SearchMediaFiles;
using Media.Api.Endpoints.Files.UpdateMediaFile;
using Media.Api.Endpoints.Files.UploadMediaFile;

namespace Media.Api.Endpoints.Files;

/// <summary>
/// Photos and PDF documents of «Медіатека»: search, card with usages, content of a document, upload, rename, move,
/// delete. Reads are <see cref="MediaAccess.Read"/> (a photo still needs «Бібліотека фото»), writes
/// <see cref="MediaAccess.Policy"/>.
/// </summary>
internal static class FilesEndpoints
{
    public static IEndpointRouteBuilder MapFilesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/media/files").WithTags("MediaFiles");
        var reads = group.MapGroup("").RequireAuthorization(MediaAccess.Read);
        SearchMediaFilesEndpoint.Map(reads);
        GetMediaFileEndpoint.Map(reads);
        GetMediaFileContentEndpoint.Map(reads);
        var writes = group.MapGroup("").RequireAuthorization(MediaAccess.Policy);
        UploadMediaFileEndpoint.Map(writes);
        UpdateMediaFileEndpoint.Map(writes);
        MoveMediaFilesEndpoint.Map(writes);
        DeleteMediaFileEndpoint.Map(writes);
        return app;
    }
}
