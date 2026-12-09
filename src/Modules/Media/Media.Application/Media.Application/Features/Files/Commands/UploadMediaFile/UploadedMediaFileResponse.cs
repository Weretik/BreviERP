using Media.Application.Features.Files.Shared;

namespace Media.Application.Features.Files.Commands.UploadMediaFile;

/// <summary>
/// The uploaded file. <see cref="Replaced"/> is true when a PDF of the same name already lay in the folder and got the
/// new content under its old id, so its links stay (CAT-020 R-14).
/// </summary>
public sealed record UploadedMediaFileResponse : MediaFileResponse
{
    public UploadedMediaFileResponse(MediaFileResponse file, bool replaced) : base(file) => Replaced = replaced;

    public bool Replaced { get; init; }
}
