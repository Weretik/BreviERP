namespace Crm.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// Section "KeepinCrm", the same as the client, supplier and deal syncs: the API key comes from Secret Manager as
/// environment variable KeepinCrm__ApiKey and is never logged. No new secret.
/// </summary>
public sealed class KeepinCrmLeadOptions
{
    public const string Section = "KeepinCrm";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.keepincrm.com/v1/";

    /// <summary>
    /// Safety stop for paging through /clients?q[lead_true]=true (KeepinCRM keeps leads among its clients); the same key
    /// as the client sync. KeepinCRM reports the real count in pagination.total_pages.
    /// </summary>
    public int ClientMaxPages { get; set; } = 1000;
}
