using Crm.Application.Features.Leads.Shared;

namespace Crm.Application.Features.Leads.Queries.GetCustomerLeads;

/// <summary>The leads that became this client, or a client merged into it, with their calls (LEAD-003 R-09).</summary>
public sealed record GetCustomerLeadsQuery(Guid CustomerPublicId) : IQuery<Result<IReadOnlyList<CustomerLeadResponse>>>;

public sealed class GetCustomerLeadsValidator : AbstractValidator<GetCustomerLeadsQuery>
{
    public GetCustomerLeadsValidator() =>
        RuleFor(x => x.CustomerPublicId).NotEqual(Guid.Empty).WithMessage("Оберіть клієнта.");
}
