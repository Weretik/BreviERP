using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Application.Features.Letters.Queries.GetUnsortedLetter;

/// <summary>Any letter of the own mailbox: it may have been sorted a moment ago, and its owner may still read it.</summary>
public sealed class GetUnsortedLetterHandler(OwnLetters own, ICorrespondenceDbContext db)
    : IQueryHandler<GetUnsortedLetterQuery, Result<LetterDto>>
{
    public async ValueTask<Result<LetterDto>> Handle(GetUnsortedLetterQuery query, CancellationToken cancellationToken)
    {
        var owner = new UserId(query.OwnerId);
        return await db.OpenAsync(own.Of(owner), new LetterId(query.Id), owner, cancellationToken) is { } letter
            ? Result.Success(letter)
            : LetterErrors.NotFound.ToResult<LetterDto>();
    }
}
