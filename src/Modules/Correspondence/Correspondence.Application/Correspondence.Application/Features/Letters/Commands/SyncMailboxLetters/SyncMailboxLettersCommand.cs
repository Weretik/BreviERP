namespace Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;

/// <summary>
/// One step of «Листування Gmail» (MAIL-001 R-12): one window of the mailbox that waited longest, up to
/// <paramref name="MaxLetters"/> unknown letters, one save.
/// </summary>
/// <param name="Skip">Mailboxes this run is done with.</param>
public sealed record SyncMailboxLettersCommand(IReadOnlyCollection<Guid> Skip,
    int MaxLetters = SyncMailboxLettersCommand.DefaultLetters) : ICommand<Result<SyncMailboxLettersResponse>>
{
    public const int DefaultLetters = 50;
    public const int MaxAllowedLetters = 500;
}

public sealed class SyncMailboxLettersValidator : AbstractValidator<SyncMailboxLettersCommand>
{
    public SyncMailboxLettersValidator()
    {
        RuleFor(x => x.Skip).NotNull();
        RuleFor(x => x.MaxLetters).InclusiveBetween(1, SyncMailboxLettersCommand.MaxAllowedLetters)
            .WithMessage($"За один крок можна прочитати від 1 до {SyncMailboxLettersCommand.MaxAllowedLetters} листів.");
    }
}
