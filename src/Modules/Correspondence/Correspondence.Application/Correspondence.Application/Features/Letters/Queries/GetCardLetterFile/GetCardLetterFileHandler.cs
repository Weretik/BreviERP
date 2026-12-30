using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;

namespace Correspondence.Application.Features.Letters.Queries.GetCardLetterFile;

public sealed class GetCardLetterFileHandler(CardLetters cards, LetterFiles files)
    : IQueryHandler<GetCardLetterFileQuery, Result<LetterFile>>
{
    public async ValueTask<Result<LetterFile>> Handle(GetCardLetterFileQuery query, CancellationToken cancellationToken) =>
        await cards.FindAsync(query.Card, query.Reader, cancellationToken) is { } scope
            ? await files.OpenAsync(scope.Letters, new LetterId(query.Id), query.PartId, cancellationToken)
            : LetterErrors.NotFound.ToResult<LetterFile>();
}
