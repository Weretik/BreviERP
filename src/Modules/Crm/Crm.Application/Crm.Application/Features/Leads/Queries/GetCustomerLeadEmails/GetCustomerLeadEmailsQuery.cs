using Crm.Application.Features.Leads.Shared.Emails;

namespace Crm.Application.Features.Leads.Queries.GetCustomerLeadEmails;

/// <summary>
/// The leads that are the same company as a client: those that became it, and those of its KeepinCRM card
/// (MAIL-001 R-04).
/// </summary>
/// <param name="CustomerPublicIds">The client and the cards merged into it.</param>
public sealed record GetCustomerLeadEmailsQuery(IReadOnlyCollection<Guid> CustomerPublicIds,
    IReadOnlyCollection<string> KeepinIds) : IQuery<IReadOnlyList<LeadEmailRow>>;

public sealed class GetCustomerLeadEmailsValidator : AbstractValidator<GetCustomerLeadEmailsQuery>
{
    public GetCustomerLeadEmailsValidator() =>
        RuleFor(x => x.CustomerPublicIds).NotEmpty().WithMessage("Оберіть клієнта.");
}
