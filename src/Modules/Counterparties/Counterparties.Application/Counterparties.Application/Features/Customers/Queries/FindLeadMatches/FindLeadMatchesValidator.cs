namespace Counterparties.Application.Features.Customers.Queries.FindLeadMatches;

public sealed class FindLeadMatchesValidator : AbstractValidator<FindLeadMatchesQuery>
{
    private const int MaxChannels = 50;

    public FindLeadMatchesValidator()
    {
        RuleFor(x => x.Lead).NotNull();
        When(x => x.Lead is not null, () =>
        {
            RuleFor(x => x.Lead.LeadId).GreaterThan(0);
            RuleFor(x => x.Lead.TaxCode).MaximumLength(80).WithMessage("ЄДРПОУ / ІПН до 80 символів.");
            RuleFor(x => x.Lead.Phones).NotNull().Must(x => x is { Count: <= MaxChannels }).WithMessage("Забагато телефонів.");
            RuleFor(x => x.Lead.Emails).NotNull().Must(x => x is { Count: <= MaxChannels }).WithMessage("Забагато адрес пошти.");
        });
    }
}
