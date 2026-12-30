namespace Correspondence.Application.Features.Letters.Queries.GetUnsortedLetters;

public sealed class GetUnsortedLettersValidator : AbstractValidator<GetUnsortedLettersQuery>
{
    public GetUnsortedLettersValidator()
    {
        RuleFor(x => x.OwnerId).GreaterThan(0).WithMessage("Невідомий користувач.");
        RuleFor(x => x.Search).MaximumLength(GetUnsortedLettersQuery.MaxSearchLength)
            .WithMessage($"Пошук може мати до {GetUnsortedLettersQuery.MaxSearchLength} символів.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Номер сторінки має бути від 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, GetUnsortedLettersQuery.MaxPageSize)
            .WithMessage($"На сторінці може бути від 1 до {GetUnsortedLettersQuery.MaxPageSize} листів.");
    }
}
