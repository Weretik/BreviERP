namespace Counterparties.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// Section "KeepinCrm", one for the client and the supplier sync. The key, base URL and pace are the shared
/// KeepinCrmConnectionOptions (BuildingBlocks); this holds only the syncs' own settings.
/// </summary>
public sealed class KeepinCrmOptions
{
    public const string Section = "KeepinCrm";

    /// <summary>KeepinCRM returns 25 suppliers per page; a shorter page is the last one.</summary>
    public int PageSize { get; set; } = 25;

    /// <summary>Safety stop for paging through /suppliers.</summary>
    public int MaxPages { get; set; } = 100;

    /// <summary>Safety stop for paging through /clients; KeepinCRM reports the real count in pagination.total_pages.</summary>
    public int ClientMaxPages { get; set; } = 1000;

    /// <summary>Brevi user that owns clients created from KeepinCRM.</summary>
    public int ClientOwnerUserId { get; set; } = 1;
}
