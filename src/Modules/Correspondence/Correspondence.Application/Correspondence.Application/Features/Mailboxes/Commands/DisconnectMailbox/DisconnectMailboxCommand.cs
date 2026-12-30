namespace Correspondence.Application.Features.Mailboxes.Commands.DisconnectMailbox;

/// <summary>«Відключити»: forgets the token of the person's own mailbox; its letters stay (MAIL-001 R-10).</summary>
public sealed record DisconnectMailboxCommand(int UserId) : ICommand<Result>;

public sealed class DisconnectMailboxValidator : AbstractValidator<DisconnectMailboxCommand>
{
    public DisconnectMailboxValidator() => RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Невідомий користувач.");
}
