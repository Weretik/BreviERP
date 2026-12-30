using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Application.Features.Letters.Queries.GetUnsortedLetters;

public sealed class GetUnsortedLettersHandler(OwnLetters own, ICorrespondenceDbContext db)
    : IQueryHandler<GetUnsortedLettersQuery, Result<UnsortedLettersDto>>
{
    public async ValueTask<Result<UnsortedLettersDto>> Handle(GetUnsortedLettersQuery query,
        CancellationToken cancellationToken)
    {
        var owner = new UserId(query.OwnerId);
        var scope = query.Hidden
            ? new OwnLettersScope(own.Of(owner).Where(x => x.Placement == LetterPlacement.Hidden), CardIndex.Empty)
            : await own.UnsortedAsync(owner, cancellationToken);
        var letters = scope.Letters.WhereSearchText(query.Search);
        var total = await letters.CountAsync(cancellationToken);
        var rows = await db.PageAsync(letters, query.Page, query.PageSize, cancellationToken);
        return Result.Success(new UnsortedLettersDto(
            rows.Select(x => new UnsortedLetterDto(x, Candidates(x, scope.Cards))).ToArray(),
            query.Page, query.PageSize, total));
    }

    private static CandidateCardDto[] Candidates(LetterRowDto letter, CardIndex cards) => letter.Correspondents
        .SelectMany(x => cards.Of(x.Address)).Distinct()
        .Select(x => new CandidateCardDto(x.CustomerPublicId, x.LeadId?.Value, cards.Name(x)))
        .OrderBy(x => x.Name, StringComparer.Ordinal).ToArray();
}
