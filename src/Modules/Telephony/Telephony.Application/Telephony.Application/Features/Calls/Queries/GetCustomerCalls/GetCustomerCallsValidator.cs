namespace Telephony.Application.Features.Calls.Queries.GetCustomerCalls;

public sealed class GetCustomerCallsValidator : AbstractValidator<GetCustomerCallsQuery>
{
    public GetCustomerCallsValidator()
    {
        RuleFor(x => x.CustomerId).NotEqual(Guid.Empty).WithMessage("Невідомий клієнт.");
        RuleFor(x => x.Kind).IsInEnum().WithMessage("Невідомий тип дзвінків.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Номер сторінки має бути від 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, GetCustomerCallsQuery.MaxPageSize)
            .WithMessage($"На сторінці може бути від 1 до {GetCustomerCallsQuery.MaxPageSize} дзвінків.");
    }
}
