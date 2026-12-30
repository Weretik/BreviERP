namespace Correspondence.Application.Features.Mailboxes.Commands.StartMailboxConnect;

/// <summary>«Підключити пошту»: Google's page for this person's own mailbox (MAIL-001 R-11).</summary>
public sealed record StartMailboxConnectCommand(int UserId) : ICommand<Result<StartMailboxConnectResponse>>;

public sealed record StartMailboxConnectResponse(string ConsentUrl);

public sealed class StartMailboxConnectValidator : AbstractValidator<StartMailboxConnectCommand>
{
    public StartMailboxConnectValidator() => RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Невідомий користувач.");
}
