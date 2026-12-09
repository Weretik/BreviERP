using BuildingBlocks.Domain.Identifiers.Products;
using Media.Application.Abstractions;
using Media.Application.Features.Files.Shared;
using Media.Domain.Files;

namespace Media.Application.Features.Files.Queries.GetMediaFileContent;

public sealed class GetMediaFileContentHandler(IMediaDbContext db, IMediaStorage storage)
    : IQueryHandler<GetMediaFileContentQuery, Result<MediaFileContent>>
{
    public async ValueTask<Result<MediaFileContent>> Handle(GetMediaFileContentQuery query, CancellationToken cancellationToken)
    {
        var file = await db.Files.AsNoTracking()
            .Where(x => x.Id == new MediaFileId(query.Id) && x.Kind == MediaFileKind.Document)
            .Select(x => new { x.PublicUrl, x.ContentType, x.FileName })
            .FirstOrDefaultAsync(cancellationToken);
        if (file is null) return Result<MediaFileContent>.NotFound(FileMessages.DocumentNotFound);
        var content = await storage.DownloadAsync(file.PublicUrl, cancellationToken);
        return Result.Success(new MediaFileContent(content, file.ContentType, file.FileName));
    }
}
