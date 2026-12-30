using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Application.Features.Letters.Queries.GetCardLetter;

/// <summary>A letter opened from a client or lead card; not found unless that card shows it (MAIL-001 R-07).</summary>
public sealed record GetCardLetterQuery(Guid Id, CardTarget Card, CardReader Reader) : IQuery<Result<LetterDto>>;

public sealed class GetCardLetterValidator : AbstractValidator<GetCardLetterQuery>
{
    public GetCardLetterValidator()
    {
        RuleFor(x => x.Id).NotEqual(Guid.Empty).WithMessage(LetterMessages.UnknownLetter);
        RuleFor(x => x.Card).Must(x => x.IsOne).WithMessage(CardTarget.OneCard);
    }
}
