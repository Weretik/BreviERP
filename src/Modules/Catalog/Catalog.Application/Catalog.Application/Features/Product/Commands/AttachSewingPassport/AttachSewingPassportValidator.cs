namespace Catalog.Application.Features.Product.Commands.AttachSewingPassport;

public sealed class AttachSewingPassportValidator : AbstractValidator<AttachSewingPassportCommand>
{
    public AttachSewingPassportValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0).WithMessage("Вкажіть модель.");
        RuleFor(x => x.MediaFileId).GreaterThan(0).WithMessage("Оберіть PDF-паспорт з бібліотеки.");
    }
}
