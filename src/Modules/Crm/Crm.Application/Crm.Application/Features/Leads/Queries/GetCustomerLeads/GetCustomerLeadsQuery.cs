using Crm.Application.Features.Leads.Shared.Emails;

namespace Crm.Application.Features.Leads.Queries.GetCustomerLeads;

/// <summary>The leads that are the same company as a client: linked to its KeepinCRM card (MAIL-001 R-04).</summary>
public sealed record GetCustomerLeadsQuery(IReadOnlyCollection<Guid> CustomerPublicIds,
    IReadOnlyCollection<string> KeepinIds) : IQuery<IReadOnlyList<LeadEmailRow>>;

public sealed class GetCustomerLeadsValidator : AbstractValidator<GetCustomerLeadsQuery>
{
    public GetCustomerLeadsValidator() =>
        RuleFor(x => x.CustomerPublicIds).NotEmpty().WithMessage("Оберіть клієнта.");
}
