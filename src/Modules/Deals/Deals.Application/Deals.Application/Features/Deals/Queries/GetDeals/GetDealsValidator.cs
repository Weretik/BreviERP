namespace Deals.Application.Features.Deals.Queries.GetDeals;

public sealed class GetDealsValidator : AbstractValidator<GetDealsQuery>
{
    public GetDealsValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Номер сторінки має бути від 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, GetDealsQuery.MaxPageSize)
            .WithMessage($"На сторінці може бути від 1 до {GetDealsQuery.MaxPageSize} угод.");
        RuleFor(x => x.Search).MaximumLength(GetDealsQuery.MaxSearchLength)
            .WithMessage($"Пошук може мати до {GetDealsQuery.MaxSearchLength} символів.");
        RuleFor(x => x.Stage).MaximumLength(Deal.NameMaxLength)
            .WithMessage($"Назва етапу може мати до {Deal.NameMaxLength} символів.");
        RuleFor(x => x.CustomerId).NotEqual(Guid.Empty).When(x => x.CustomerId is not null)
            .WithMessage("Невідомий клієнт.");
        RuleFor(x => x.ResponsibleUserId).GreaterThan(0).When(x => x.ResponsibleUserId is not null)
            .WithMessage("Невідомий відповідальний.");
        RuleFor(x => x.OpenedTo).GreaterThanOrEqualTo(x => x.OpenedFrom)
            .When(x => x.OpenedFrom is not null && x.OpenedTo is not null)
            .WithMessage("Кінець періоду не може бути раніше за початок.");
    }
}
