namespace Counterparties.Application.Features.Customers.Queries.GetLeadHolder;

public sealed class GetLeadHolderValidator : AbstractValidator<GetLeadHolderQuery>
{
    public GetLeadHolderValidator() => RuleFor(x => x.LeadId).GreaterThan(0);
}
