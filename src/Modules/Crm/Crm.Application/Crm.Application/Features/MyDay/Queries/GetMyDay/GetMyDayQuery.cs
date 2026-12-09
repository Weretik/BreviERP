namespace Crm.Application.Features.MyDay.Queries.GetMyDay;

/// <summary>«Мій день» of the signed-in user (LEAD-001 R-17): own leads to call and own tasks for today.</summary>
public sealed record GetMyDayQuery(int UserId) : IQuery<Result<MyDayResponse>>;

public sealed class GetMyDayValidator : AbstractValidator<GetMyDayQuery>
{
    public GetMyDayValidator() => RuleFor(x => x.UserId).GreaterThan(0);
}
