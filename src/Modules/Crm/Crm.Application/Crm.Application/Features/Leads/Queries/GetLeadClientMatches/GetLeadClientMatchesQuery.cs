using Crm.Application.Features.Leads.Shared;

namespace Crm.Application.Features.Leads.Queries.GetLeadClientMatches;

/// <summary>Client cards that may already be the lead's company, before it is converted (LEAD-003 R-02).</summary>
public sealed record GetLeadClientMatchesQuery(long Id, string? TaxCode) : IQuery<Result<LeadClientMatchesResponse>>;

public sealed class GetLeadClientMatchesValidator : AbstractValidator<GetLeadClientMatchesQuery>
{
    public GetLeadClientMatchesValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.TaxCode).MaximumLength(80).WithMessage("ЄДРПОУ / ІПН до 80 символів.");
    }
}
