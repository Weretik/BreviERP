using Crm.Domain.Leads.Identifiers;
using BuildingBlocks.Domain.Entity;
namespace Crm.Domain.Leads;

/// <summary>The last run of a leads source, shown on the leads statistics page (LEAD-001 R-03, R-16). One row each.</summary>
public sealed class LeadSyncState : IAggregateRoot
{
    public const string GoogleSheet = "google-leads";

    /// <summary>The KeepinCRM leads import (R-16).</summary>
    public const string KeepinCrm = "keepin-leads";

    private LeadSyncState() { }

    private LeadSyncState(string id) => Id = new LeadSyncStateId(id);

    public static LeadSyncState Create(string id) =>
        new(id);

    public LeadSyncStateId Id { get; private set; }
    public DateTimeOffset? LastRunAt { get; private set; }
    public DateTimeOffset? LastSuccessAt { get; private set; }
    public int Rows { get; private set; }
    public int Added { get; private set; }
    public int Updated { get; private set; }
    public string? Error { get; private set; }

    /// <summary>What the last successful run left out (rows with a repeated ID); null when nothing.</summary>
    public string? Warning { get; private set; }

    public void Succeeded(DateTimeOffset now, int rows, int added, int updated, string? warning = null)
    {
        LastRunAt = now;
        LastSuccessAt = now;
        Rows = rows;
        Added = added;
        Updated = updated;
        Error = null;
        Warning = warning is null ? null : LeadLimits.Cut(warning, LeadLimits.LongText);
    }

    public void Failed(DateTimeOffset now, string error)
    {
        LastRunAt = now;
        Error = LeadLimits.Cut(error, LeadLimits.LongText);
    }
}
