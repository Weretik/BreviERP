using BuildingBlocks.Application.Idempotency;
using Correspondence.Application.Abstractions.Gmail;
using Microsoft.Extensions.Logging;

namespace Correspondence.Application.Features.Mailboxes.Commands.CompleteMailboxConnect;

public sealed class CompleteMailboxConnectHandler(
    IGmailConsent consent,
    IMailboxProtector protector,
    IMailboxRepository mailboxes,
    ICorrespondenceDbContext db,
    TimeProvider time,
    ILogger<CompleteMailboxConnectHandler> logger) : ICommandHandler<CompleteMailboxConnectCommand, Result<string>>
{
    public async ValueTask<Result<string>> Handle(CompleteMailboxConnectCommand command,
        CancellationToken cancellationToken)
    {
        // A link sent to somebody else must not connect their mailbox to the sender's account.
        if (protector.UnprotectState(command.State) is not { } state || state.UserId != command.SignedInUserId)
            return Back("error", "expired");
        if (!string.IsNullOrEmpty(command.Error) || string.IsNullOrEmpty(command.Code)) return Back("error", "denied");

        var grant = await consent.ExchangeCodeAsync(command.Code, cancellationToken);
        if (!grant.IsOk || EmailAddress.Create(grant.Value!.Email) is not { IsSuccess: true } address)
        {
            logger.LogWarning("Gmail reading consent of user {UserId} failed: {Reason}", state.UserId, grant.Reason);
            return Back("error", "google");
        }

        var connected = await ConnectAsync(state, address.Value, protector.ProtectToken(grant.Value.RefreshToken),
            cancellationToken);
        if (connected.IsFailure) return Back("error", Reason(connected.Error!));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Back("error", "twice");
        }

        logger.LogInformation("Gmail reading connected for user {UserId}", state.UserId);
        return Back("connected", null);
    }

    private async Task<DomainResult> ConnectAsync(ConsentState state, EmailAddress address, string token,
        CancellationToken cancellationToken)
    {
        var owner = new UserId(state.UserId);
        var now = time.GetUtcNow();
        if (await mailboxes.FindConnectedAsync(owner, cancellationToken) is { } current && current.Address != address.Value)
            return MailboxErrors.AnotherConnected;
        if (await mailboxes.FindByAddressAsync(address, cancellationToken) is { } known)
            return known.Connect(owner, state.UserName, token, now);

        var created = Mailbox.Create(owner, state.UserName, address, token, now);
        if (created.IsSuccess) mailboxes.Add(created.Value);
        return created.WithoutValue();
    }

    private static string Reason(Error error) =>
        error == MailboxErrors.AddressTaken ? "taken" : error == MailboxErrors.AnotherConnected ? "another" : "google";

    private Result<string> Back(string outcome, string? reason) => Result.Success(consent.ReturnUrl(outcome, reason));
}
