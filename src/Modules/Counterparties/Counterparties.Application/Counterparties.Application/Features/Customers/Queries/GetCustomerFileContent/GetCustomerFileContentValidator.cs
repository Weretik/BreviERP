namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFileContent;

public sealed class GetCustomerFileContentValidator : AbstractValidator<GetCustomerFileContentQuery>
{
    public GetCustomerFileContentValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.FileId).NotEmpty().WithMessage("Оберіть файл.");
    }
}
