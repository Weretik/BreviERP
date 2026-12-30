using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Application.Features.Letters.Queries.GetCardLetters;

public sealed class GetCardLettersHandler(CardLetters cards, ICorrespondenceDbContext db)
    : IQueryHandler<GetCardLettersQuery, Result<CardLettersDto>>
{
    public async ValueTask<Result<CardLettersDto>> Handle(GetCardLettersQuery query, CancellationToken cancellationToken)
    {
        var scope = await cards.FindAsync(query.Card, query.Reader, cancellationToken);
        if (scope is null) return Result.NotFound(LetterMessages.CardNotFound);

        var letters = query.Direction is { } direction ? scope.Letters.Where(x => x.Direction == direction) : scope.Letters;
        var total = await letters.CountAsync(cancellationToken);
        var items = await db.PageAsync(letters, query.Page, query.PageSize, cancellationToken);
        var connected = await db.Mailboxes.AsNoTracking().AnyAsync(x => x.ProtectedRefreshToken != null, cancellationToken);
        return Result.Success(new CardLettersDto(items, query.Page, query.PageSize, total, scope.HasAddresses, connected));
    }
}
