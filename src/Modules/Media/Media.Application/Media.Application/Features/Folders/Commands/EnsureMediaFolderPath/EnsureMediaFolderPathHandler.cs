using Media.Application.Abstractions;
using Media.Application.Features.Folders.Shared;

namespace Media.Application.Features.Folders.Commands.EnsureMediaFolderPath;

public sealed class EnsureMediaFolderPathHandler(IMediaDbContext db, TimeProvider clock)
    : ICommandHandler<EnsureMediaFolderPathCommand, Result<int>>
{
    public async ValueTask<Result<int>> Handle(EnsureMediaFolderPathCommand command, CancellationToken cancellationToken) =>
        await MediaFolderPaths.EnsureAsync(db, command.Names, clock, cancellationToken);
}
