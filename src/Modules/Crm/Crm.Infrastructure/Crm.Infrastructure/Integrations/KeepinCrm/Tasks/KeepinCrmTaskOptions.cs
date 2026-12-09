namespace Crm.Infrastructure.Integrations.KeepinCrm.Tasks;

/// <summary>
/// Section "KeepinCrm", the same as every KeepinCRM reader: the key, base URL and pace are the shared
/// KeepinCrmConnectionOptions (BuildingBlocks, TSK-002 D6); this holds only the task import's safety stop.
/// </summary>
public sealed class KeepinCrmTaskOptions
{
    public const string Section = "KeepinCrm";

    /// <summary>Safety stop for paging through /tasks; KeepinCRM reports the real count in pagination.total_pages.</summary>
    public int TaskMaxPages { get; set; } = 1000;
}
