namespace Crm.Application.Features.MyDay.Queries.GetMyDay;

/// <summary>«Мій день» of the signed-in user (LEAD-001 R-17): own leads to call and own tasks.</summary>
/// <param name="Date">The Kyiv day chosen in the calendar (правка 74); null is the list of what to do now.</param>
public sealed record GetMyDayQuery(int UserId, DateOnly? Date = null) : IQuery<Result<MyDayResponse>>;

public sealed class GetMyDayValidator : AbstractValidator<GetMyDayQuery>
{
    public GetMyDayValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.Date!.Value.Year).InclusiveBetween(2020, 2100).When(x => x.Date is not null)
            .WithMessage("Дата поза допустимими межами.");
    }
}
