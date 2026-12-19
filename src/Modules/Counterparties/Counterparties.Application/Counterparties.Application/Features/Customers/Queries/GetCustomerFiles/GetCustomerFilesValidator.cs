namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFiles;

public sealed class GetCustomerFilesValidator : AbstractValidator<GetCustomerFilesQuery>
{
    public GetCustomerFilesValidator() => RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
}
