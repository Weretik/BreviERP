namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNotes;

public sealed class GetCustomerNotesValidator : AbstractValidator<GetCustomerNotesQuery>
{
    public GetCustomerNotesValidator() => RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
}
