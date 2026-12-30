using Correspondence.Application.Features.Letters.Shared;

namespace Correspondence.Application.Features.Letters.Commands.HideLetters;

/// <summary>«Приховати»: takes letters that are nobody's out of «Нерозібрані листи» (MAIL-001 R-09).</summary>
public sealed record HideLettersCommand(IReadOnlyCollection<Guid> Ids, int OwnerId) : ICommand<Result>
{
    public const int MaxLetters = 100;
}

public sealed class HideLettersValidator : AbstractValidator<HideLettersCommand>
{
    public HideLettersValidator()
    {
        RuleFor(x => x.Ids).NotEmpty().WithMessage("Оберіть листи.")
            .Must(x => x.Count <= HideLettersCommand.MaxLetters)
            .WithMessage($"За один раз можна обрати до {HideLettersCommand.MaxLetters} листів.");
        RuleForEach(x => x.Ids).NotEqual(Guid.Empty).WithMessage(LetterMessages.UnknownLetter);
        RuleFor(x => x.OwnerId).GreaterThan(0).WithMessage("Невідомий користувач.");
    }
}
