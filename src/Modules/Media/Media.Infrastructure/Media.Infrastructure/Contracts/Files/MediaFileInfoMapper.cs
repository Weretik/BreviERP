using Media.Application.Features.Files.Shared;
using Media.Contracts.Files;

namespace Media.Infrastructure.Contracts.Files;

internal static class MediaFileInfoMapper
{
    public static MediaFileInfo From(MediaFileResponse x) => new(x.Id, x.FileName, x.PublicUrl, x.ThumbnailUrl, x.Width,
        x.Height, x.Kind == MediaFileKindNames.Document, x.PageCount, x.ContentUrl);
}
