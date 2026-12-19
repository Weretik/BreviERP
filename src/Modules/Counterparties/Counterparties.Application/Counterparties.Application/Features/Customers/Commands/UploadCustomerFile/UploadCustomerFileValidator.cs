using Counterparties.Domain.Customers.Files;

namespace Counterparties.Application.Features.Customers.Commands.UploadCustomerFile;

public sealed class UploadCustomerFileValidator : AbstractValidator<UploadCustomerFileCommand>
{
    public UploadCustomerFileValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Оберіть клієнта.");
        RuleFor(x => x.Actor.UserId).GreaterThan(0).WithMessage("Увійдіть знову.");
        RuleFor(x => x.Content).NotNull().WithMessage("Оберіть файл.");
        RuleFor(x => x.DisplayName).NotEmpty().WithMessage("Назва файлу обов'язкова.")
            .MaximumLength(CustomerFile.NameMaxLength).WithMessage($"Назва файлу — не довше {CustomerFile.NameMaxLength} символів.");
        RuleFor(x => x.ContentType).MaximumLength(CustomerFile.ContentTypeMaxLength)
            .WithMessage("Невідомий тип файлу.");
        RuleFor(x => x.SizeInBytes).GreaterThan(0).WithMessage("Файл порожній.")
            .LessThanOrEqualTo(CustomerFile.MaxBytes).WithMessage("Файл більший за 100 МБ.");
    }
}
