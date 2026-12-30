namespace Counterparties.Application.Features.Customers.Queries.GetCustomerEmails;

public sealed class GetCustomerEmailsValidator : AbstractValidator<GetCustomerEmailsQuery>
{
    public GetCustomerEmailsValidator()
    {
        RuleFor(x => x.PublicId).NotEqual(Guid.Empty).WithMessage("Оберіть клієнта.");
    }
}
