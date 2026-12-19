namespace Crm.Application.Features.Quotes.Queries.GetQuoteNumbersForCustomers;

public sealed class GetQuoteNumbersForCustomersValidator : AbstractValidator<GetQuoteNumbersForCustomersQuery>
{
    public const int MaxCustomers = 50;

    public GetQuoteNumbersForCustomersValidator()
    {
        RuleFor(x => x.CustomerPublicIds).NotNull().Must(x => x is { Count: > 0 and <= MaxCustomers })
            .WithMessage($"Оберіть від 1 до {MaxCustomers} клієнтів.");
    }
}
