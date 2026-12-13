namespace Telephony.Infrastructure.Integrations.Binotel;

/// <summary>
/// Section <c>Binotel</c> (TEL-001 D7, D8, R-05). <see cref="Key"/>, <see cref="Secret"/> and <see cref="WebhookToken"/>
/// come from Secret Manager (<c>binotel-key</c>, <c>binotel-secret</c>, <c>binotel-webhook-token</c>) and are never
/// logged; the rest are plain environment variables.
/// </summary>
public sealed class BinotelOptions
{
    public const string Section = "Binotel";

    public string? Key { get; set; }
    public string? Secret { get; set; }
    public string? WebhookToken { get; set; }
    public string BaseUrl { get; set; } = "https://api.binotel.com/api/4.0/";

    /// <summary>When set, a webhook call of another Binotel company is refused.</summary>
    public string? CompanyId { get; set; }

    /// <summary>Comma-separated addresses Binotel posts from; empty allows any address (the token still applies).</summary>
    public string? AllowedIps { get; set; }

    public int RequestsPerMinute { get; set; } = 60;

    /// <summary>How long to wait before the one retry after Binotel's error 106 «too frequent».</summary>
    public int TooFrequentWaitSeconds { get; set; } = 30;
}
