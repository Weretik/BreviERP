using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Domain.Customers.Sources;

namespace Counterparties.Domain.Customers;

/// <summary>
/// «Вид діяльності» and «Кількість працівників» (CP-002 R-09): changed with the card's details, filled from KeepinCRM until
/// somebody changes them in Brevi.
/// </summary>
public sealed partial class Customer
{
    public string? ActivityType { get; private set; }
    public EmployeeCount? EmployeeCount { get; private set; }

    /// <summary>What the sync last wrote into the profile; null when it never did.</summary>
    public SourceFingerprint? ProfileSourceFingerprint { get; private set; }

    public CustomerProfile Profile => new(ActivityType, EmployeeCount);

    public DomainResult<SourceSyncOutcome> SyncProfile(CustomerProfile profile)
    {
        var current = ProfileFingerprint(Profile);
        var edited = ProfileSourceFingerprint is { } last
            ? last != current
            : ActivityType is not null || EmployeeCount is not null;
        var target = ProfileFingerprint(profile);
        if (target == current)
        {
            ProfileSourceFingerprint = target;
            return SourceSyncOutcome.Unchanged;
        }

        if (edited) return SourceSyncOutcome.KeptBreviEdit;
        var revised = Revise(ChangeAuthor.KeepinCrm, Revision, Kind, DisplayName, LegalName, TaxIdentity, Active, profile);
        if (revised.IsFailure) return revised.Error!;
        ProfileSourceFingerprint = target;
        return SourceSyncOutcome.Changed;
    }

    private void ApplyProfile(CustomerProfile profile)
    {
        ActivityType = profile.ActivityType;
        EmployeeCount = profile.EmployeeCount;
    }

    private static SourceFingerprint ProfileFingerprint(CustomerProfile profile) =>
        Sources.SourceFingerprint.Of("profile", profile.ActivityType, profile.EmployeeCount?.Value);
}
