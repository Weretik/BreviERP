using Crm.Application.Features.Leads.Shared.Emails;

namespace Crm.Application.Features.Leads.Queries.GetLeadsByEmails;

/// <summary>Every lead, open or closed, that has one of these e-mails in its texts (MAIL-001 R-04).</summary>
public sealed record GetLeadsByEmailsQuery(IReadOnlyCollection<string> Emails) : IQuery<IReadOnlyList<LeadEmailRow>>;

public sealed class GetLeadsByEmailsValidator : AbstractValidator<GetLeadsByEmailsQuery>
{
    public GetLeadsByEmailsValidator() => RuleFor(x => x.Emails).NotEmpty().WithMessage("Вкажіть адреси пошти.");
}
