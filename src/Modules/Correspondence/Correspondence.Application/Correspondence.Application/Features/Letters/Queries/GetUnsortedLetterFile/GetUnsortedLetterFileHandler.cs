using Correspondence.Application.Features.Letters.Shared;

namespace Correspondence.Application.Features.Letters.Queries.GetUnsortedLetterFile;

public sealed class GetUnsortedLetterFileHandler(OwnLetters own, LetterFiles files)
    : IQueryHandler<GetUnsortedLetterFileQuery, Result<LetterFile>>
{
    public async ValueTask<Result<LetterFile>> Handle(GetUnsortedLetterFileQuery query,
        CancellationToken cancellationToken) =>
        await files.OpenAsync(own.Of(new UserId(query.OwnerId)), new LetterId(query.Id), query.PartId, cancellationToken);
}
