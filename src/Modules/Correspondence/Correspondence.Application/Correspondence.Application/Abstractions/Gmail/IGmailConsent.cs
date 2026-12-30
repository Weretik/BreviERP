namespace Correspondence.Application.Abstractions.Gmail;

/// <summary>What Google granted: the mailbox address it confirmed and the lasting token.</summary>
public sealed record GmailGrant(string Email, string RefreshToken);

/// <summary>Google's consent for reading a mailbox (MAIL-001 R-11).</summary>
public interface IGmailConsent
{
    /// <summary>False without the OAuth client: the whole module is off (D7).</summary>
    bool IsConfigured { get; }

    /// <summary>Google's page where the person picks the mailbox and allows reading.</summary>
    Uri ConsentUrl(string state);

    Task<GmailRead<GmailGrant>> ExchangeCodeAsync(string code, CancellationToken cancellationToken);

    /// <summary>The admin page the browser returns to, with what happened.</summary>
    string ReturnUrl(string outcome, string? reason);
}
