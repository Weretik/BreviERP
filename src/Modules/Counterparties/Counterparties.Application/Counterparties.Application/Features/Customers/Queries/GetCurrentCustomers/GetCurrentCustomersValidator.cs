namespace Counterparties.Application.Features.Customers.Queries.GetCurrentCustomers;

public sealed class GetCurrentCustomersValidator : AbstractValidator<GetCurrentCustomersQuery>
{
    public GetCurrentCustomersValidator()
    {
        RuleFor(x => x.PublicIds).NotEmpty().WithMessage("Оберіть клієнтів.")
            .Must(x => x.Count <= GetCurrentCustomersQuery.MaxIds)
            .WithMessage($"За один раз можна шукати до {GetCurrentCustomersQuery.MaxIds} клієнтів.");
    }
}
