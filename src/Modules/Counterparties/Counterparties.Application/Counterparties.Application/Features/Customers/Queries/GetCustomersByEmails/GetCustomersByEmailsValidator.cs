namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByEmails;

public sealed class GetCustomersByEmailsValidator : AbstractValidator<GetCustomersByEmailsQuery>
{
    public GetCustomersByEmailsValidator()
    {
        RuleFor(x => x.Emails).NotEmpty().WithMessage("Вкажіть адреси пошти.")
            .Must(x => x.Count <= GetCustomersByEmailsQuery.MaxEmails)
            .WithMessage($"За один раз можна шукати до {GetCustomersByEmailsQuery.MaxEmails} адрес.");
    }
}
