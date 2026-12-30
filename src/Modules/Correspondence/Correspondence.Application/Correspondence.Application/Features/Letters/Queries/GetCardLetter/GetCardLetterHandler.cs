using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Application.Features.Letters.Queries.GetCardLetter;

public sealed class GetCardLetterHandler(CardLetters cards, ICorrespondenceDbContext db)
    : IQueryHandler<GetCardLetterQuery, Result<LetterDto>>
{
    public async ValueTask<Result<LetterDto>> Handle(GetCardLetterQuery query, CancellationToken cancellationToken)
    {
        var scope = await cards.FindAsync(query.Card, query.Reader, cancellationToken);
        return scope is not null && await db.OpenAsync(scope.Letters, new LetterId(query.Id),
            new UserId(query.Reader.UserId), cancellationToken) is { } letter
            ? Result.Success(letter)
            : LetterErrors.NotFound.ToResult<LetterDto>();
    }
}
