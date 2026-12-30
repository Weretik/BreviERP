namespace Correspondence.Application.Features.Mailboxes.Commands.CompleteMailboxConnect;

/// <summary>
/// Google sent the browser back (MAIL-001 R-11): saves the mailbox and answers the admin address to go to, with what
/// happened. It always succeeds, so the person lands in the admin.
/// </summary>
/// <param name="SignedInUserId">Who is signed in to Brevi in this browser; must be who started the consent.</param>
public sealed record CompleteMailboxConnectCommand(string? Code, string? State, string? Error, int? SignedInUserId)
    : ICommand<Result<string>>;

/// <summary>Values come from Google through the browser: only their size is limited, the handler checks the state.</summary>
public sealed class CompleteMailboxConnectValidator : AbstractValidator<CompleteMailboxConnectCommand>
{
    public CompleteMailboxConnectValidator()
    {
        RuleFor(x => x.Code).MaximumLength(2000).WithMessage("Завеликий код Google.");
        RuleFor(x => x.State).MaximumLength(4000).WithMessage("Завеликий стан підключення.");
        RuleFor(x => x.Error).MaximumLength(200).WithMessage("Завелика помилка Google.");
    }
}
