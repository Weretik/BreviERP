using Correspondence.Application.Features.Letters.Shared.Cards;

namespace Correspondence.Application.Features.Letters.Queries.GetCardLetters;

public sealed class GetCardLettersValidator : AbstractValidator<GetCardLettersQuery>
{
    public GetCardLettersValidator()
    {
        RuleFor(x => x.Card).Must(x => x.IsOne).WithMessage(CardTarget.OneCard);
        RuleFor(x => x.Direction).IsInEnum().WithMessage("Невідомий напрям листів.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Номер сторінки має бути від 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, GetCardLettersQuery.MaxPageSize)
            .WithMessage($"На сторінці може бути від 1 до {GetCardLettersQuery.MaxPageSize} листів.");
    }
}
