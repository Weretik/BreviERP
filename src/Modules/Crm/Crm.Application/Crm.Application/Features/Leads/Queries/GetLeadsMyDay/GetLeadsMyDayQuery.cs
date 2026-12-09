using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;

namespace Crm.Application.Features.Leads.Queries.GetLeadsMyDay;

/// <summary>The old «Мій день» of the leads page (R-09); replaced by `GetMyDay` (R-17) and removed once the admin uses it.</summary>
public sealed record GetLeadsMyDayQuery(LeadActor Actor) : IQuery<Result<LeadMyDayResponse>>;

public sealed class GetLeadsMyDayValidator : AbstractValidator<GetLeadsMyDayQuery>
{
    public GetLeadsMyDayValidator() => RuleFor(x => x.Actor).NotNull();
}
