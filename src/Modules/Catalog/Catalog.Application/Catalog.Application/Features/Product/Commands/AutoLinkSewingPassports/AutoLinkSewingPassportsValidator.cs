namespace Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;

public sealed class AutoLinkSewingPassportsValidator : AbstractValidator<AutoLinkSewingPassportsCommand>
{
    private const int FileNameMaxLength = 255;

    public AutoLinkSewingPassportsValidator()
    {
        RuleFor(x => x.Files).NotEmpty().WithMessage("Додайте хоча б один PDF-паспорт.")
            .Must(x => x.Count <= AutoLinkSewingPassportsCommand.MaxFiles)
            .WithMessage($"Не більше {AutoLinkSewingPassportsCommand.MaxFiles} файлів за раз.")
            .Must(x => x.Select(f => f?.MediaFileId).Distinct().Count() == x.Count).WithMessage("Файл повторюється.");
        RuleForEach(x => x.Files).NotNull().WithMessage("Вкажіть файл.").ChildRules(file =>
        {
            file.RuleFor(x => x.MediaFileId).GreaterThan(0).WithMessage("Вкажіть файл з бібліотеки.");
            file.RuleFor(x => x.FileName).NotEmpty().WithMessage("Вкажіть назву файлу.")
                .MaximumLength(FileNameMaxLength).WithMessage($"Назва файлу — до {FileNameMaxLength} символів.");
        });
    }
}
