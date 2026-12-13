namespace Telephony.Application.Abstractions.Binotel;

/// <summary>
/// What is set up for Binotel (TEL-001 D7, D8), never the secret values to anybody but the webhook check. Without key and
/// secret the API is off; without the token the webhook is off.
/// </summary>
public interface IBinotelSettings
{
    bool ApiConfigured { get; }

    bool WebhookConfigured { get; }

    /// <summary>True when <paramref name="token"/> is the configured webhook token (constant-time compare).</summary>
    bool WebhookTokenMatches(string? token);

    /// <summary>True when no company is configured or <paramref name="companyId"/> is it.</summary>
    bool CompanyAllowed(string? companyId);

    /// <summary>True when no address list is configured or <paramref name="address"/> is on it.</summary>
    bool AddressAllowed(string? address);
}
