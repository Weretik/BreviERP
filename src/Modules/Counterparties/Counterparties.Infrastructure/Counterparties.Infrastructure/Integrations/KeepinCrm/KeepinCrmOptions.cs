namespace Counterparties.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// Section "KeepinCrm", one for the client and the supplier sync. The API key comes from Secret Manager as environment
/// variable KeepinCrm__ApiKey and is never logged.
/// </summary>
public sealed class KeepinCrmOptions
{
    public const string Section = "KeepinCrm";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.keepincrm.com/v1/";

    /// <summary>KeepinCRM returns 25 suppliers per page; a shorter page is the last one.</summary>
    public int PageSize { get; set; } = 25;

    /// <summary>Safety stop for paging through /suppliers.</summary>
    public int MaxPages { get; set; } = 100;

    /// <summary>Safety stop for paging through /clients; KeepinCRM reports the real count in pagination.total_pages.</summary>
    public int ClientMaxPages { get; set; } = 1000;

    /// <summary>Brevi user that owns clients created from KeepinCRM.</summary>
    public int ClientOwnerUserId { get; set; } = 1;
}
