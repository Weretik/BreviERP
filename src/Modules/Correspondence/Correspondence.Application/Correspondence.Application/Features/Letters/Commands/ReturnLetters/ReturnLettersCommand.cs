using Correspondence.Application.Features.Letters.Shared;

namespace Correspondence.Application.Features.Letters.Commands.ReturnLetters;

/// <summary>«Повернути»: forgets the choice, so the letters go by their addresses again (MAIL-001 R-09).</summary>
public sealed record ReturnLettersCommand(IReadOnlyCollection<Guid> Ids, int OwnerId) : ICommand<Result>
{
    public const int MaxLetters = 100;
}

public sealed class ReturnLettersValidator : AbstractValidator<ReturnLettersCommand>
{
    public ReturnLettersValidator()
    {
        RuleFor(x => x.Ids).NotEmpty().WithMessage("Оберіть листи.")
            .Must(x => x.Count <= ReturnLettersCommand.MaxLetters)
            .WithMessage($"За один раз можна обрати до {ReturnLettersCommand.MaxLetters} листів.");
        RuleForEach(x => x.Ids).NotEqual(Guid.Empty).WithMessage(LetterMessages.UnknownLetter);
        RuleFor(x => x.OwnerId).GreaterThan(0).WithMessage("Невідомий користувач.");
    }
}
