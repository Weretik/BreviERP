namespace Counterparties.Application.Features.Suppliers.Queries.GetSupplierByName;

public sealed class GetSupplierByNameValidator : AbstractValidator<GetSupplierByNameQuery>
{
    public GetSupplierByNameValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву постачальника.")
            .MaximumLength(200).WithMessage("Назва постачальника не може бути довшою за 200 символів.");
    }
}
