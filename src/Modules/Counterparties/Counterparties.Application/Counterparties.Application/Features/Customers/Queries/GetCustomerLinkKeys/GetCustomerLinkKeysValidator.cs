namespace Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;

public sealed class GetCustomerLinkKeysValidator : AbstractValidator<GetCustomerLinkKeysQuery>
{
    public GetCustomerLinkKeysValidator()
    {
        RuleFor(x => x.PublicId).NotEqual(Guid.Empty).WithMessage("Оберіть клієнта.");
    }
}
