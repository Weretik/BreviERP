namespace Correspondence.Application.Abstractions.Gmail;

/// <summary>Who started the consent.</summary>
public sealed record ConsentState(int UserId, string UserName);

/// <summary>Encrypts the saved tokens and signs the short-lived consent state.</summary>
public interface IMailboxProtector
{
    string ProtectToken(string refreshToken);

    /// <summary>Null when it cannot be decrypted: the mailbox must be connected again.</summary>
    string? UnprotectToken(string protectedToken);

    string ProtectState(ConsentState state, TimeSpan lifetime);

    /// <summary>Null when the state is forged or expired.</summary>
    ConsentState? UnprotectState(string? state);
}
