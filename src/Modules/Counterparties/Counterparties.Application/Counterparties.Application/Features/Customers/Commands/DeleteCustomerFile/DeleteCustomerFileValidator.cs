namespace Counterparties.Application.Features.Customers.Commands.DeleteCustomerFile;

public sealed class DeleteCustomerFileValidator : AbstractValidator<DeleteCustomerFileCommand>
{
    public DeleteCustomerFileValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.FileId).NotEmpty().WithMessage("Оберіть файл.");
        RuleFor(x => x.Actor.UserId).GreaterThan(0).WithMessage("Увійдіть знову.");
    }
}
