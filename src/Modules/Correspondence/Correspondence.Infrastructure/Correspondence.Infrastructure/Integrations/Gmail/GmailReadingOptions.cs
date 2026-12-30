namespace Correspondence.Infrastructure.Integrations.Gmail;

/// <summary>
/// Section <c>Correspondence:Gmail</c> (MAIL-001 D5, D7, R-14). The client id and secret are those that send КП, from
/// Secret Manager (<c>crm-gmail-client-id</c>, <c>crm-gmail-client-secret</c>); without them the module is off.
/// </summary>
public sealed class GmailReadingOptions
{
    public const string Section = "Correspondence:Gmail";

    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";

    /// <summary>The callback registered in Google.</summary>
    public string RedirectUri { get; set; } = "https://api.brevi.com.ua/api/correspondence/mailbox/google-callback";

    /// <summary>The admin page the callback returns the browser to.</summary>
    public string ReturnPage { get; set; } = "https://office.brevi.com.ua/crm/unsorted-letters";

    /// <summary>Full letters read a minute; Google allows 100 for one mailbox.</summary>
    public int LettersPerMinute { get; set; } = 90;

    /// <summary>The wait before the one repeat after «too many requests» or a failure of Google.</summary>
    public int RetryWaitSeconds { get; set; } = 20;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret)
                                && Uri.TryCreate(RedirectUri, UriKind.Absolute, out _);
}
