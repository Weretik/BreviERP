using Correspondence.Application.Abstractions.Gmail;

namespace Correspondence.Application.Features.Mailboxes.Commands.StartMailboxConnect;

public sealed class StartMailboxConnectHandler(IGmailConsent consent, IMailboxStaff staff, IMailboxProtector protector)
    : ICommandHandler<StartMailboxConnectCommand, Result<StartMailboxConnectResponse>>
{
    public const string NotConfigured = "Читання пошти ще не налаштовано на сервері.";
    public const string UnknownUser = "Користувача не знайдено або його заблоковано.";

    /// <summary>Google must send the browser back within this time.</summary>
    private static readonly TimeSpan StateLifetime = TimeSpan.FromMinutes(15);

    public async ValueTask<Result<StartMailboxConnectResponse>> Handle(StartMailboxConnectCommand command,
        CancellationToken cancellationToken)
    {
        if (!consent.IsConfigured) return Result.Conflict(NotConfigured);
        if (await staff.FindNameAsync(command.UserId, cancellationToken) is not { } name) return Result.Conflict(UnknownUser);
        var state = protector.ProtectState(new ConsentState(command.UserId, name), StateLifetime);
        return Result.Success(new StartMailboxConnectResponse(consent.ConsentUrl(state).AbsoluteUri));
    }
}
