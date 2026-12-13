namespace Counterparties.Domain.Customers.Sources;

/// <summary>What one KeepinCRM value did to a client card (CP-002 R-04).</summary>
public enum SourceSyncOutcome
{
    Unchanged,
    Changed,
    /// <summary>Somebody changed it in Brevi since the last sync, so the sync left it as it is.</summary>
    KeptBreviEdit,
}
