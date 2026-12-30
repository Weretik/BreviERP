using Crm.Application.Features.Leads.Shared.Emails;

namespace Crm.Application.Features.Leads.Queries.GetLeadEmails;

/// <summary>One lead with its e-mails, for «Листування» (MAIL-001 R-04); null when there is none.</summary>
public sealed record GetLeadEmailsQuery(long Id) : IQuery<LeadEmailRow?>;

public sealed class GetLeadEmailsValidator : AbstractValidator<GetLeadEmailsQuery>
{
    public GetLeadEmailsValidator() => RuleFor(x => x.Id).GreaterThan(0).WithMessage("Оберіть лід.");
}
