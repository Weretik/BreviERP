using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Domain.Customers.Sources;

namespace Counterparties.Domain.Customers;

/// <summary>
/// «Вид діяльності» and «Кількість працівників» (CP-002 R-09): changed with the card's details, filled from KeepinCRM, each field
/// until somebody changes it in Brevi.
/// </summary>
public sealed partial class Customer
{
    public string? ActivityType { get; private set; }
    public EmployeeCount? EmployeeCount { get; private set; }

    /// <summary>Staff set or cleared «Вид діяльності» in Brevi, so the sync leaves it as it is.</summary>
    public bool ActivityTypeKeptByStaff { get; private set; }

    /// <summary>Staff set or cleared «Кількість працівників» in Brevi, so the sync leaves it as it is.</summary>
    public bool EmployeeCountKeptByStaff { get; private set; }

    public CustomerProfile Profile => new(ActivityType, EmployeeCount);

    /// <summary>Each field follows KeepinCRM on its own; an empty KeepinCRM value never clears a filled one.</summary>
    public DomainResult<SourceSyncOutcome> SyncProfile(CustomerProfile source)
    {
        var activity = ActivityTypeKeptByStaff ? ActivityType : source.ActivityType ?? ActivityType;
        var employees = EmployeeCountKeptByStaff ? EmployeeCount : source.EmployeeCount ?? EmployeeCount;
        if (activity == ActivityType && employees == EmployeeCount)
        {
            var differs = (source.ActivityType is not null && source.ActivityType != ActivityType)
                || (source.EmployeeCount is not null && source.EmployeeCount != EmployeeCount);
            return differs ? SourceSyncOutcome.KeptBreviEdit : SourceSyncOutcome.Unchanged;
        }

        var revised = Revise(ChangeAuthor.KeepinCrm, Revision, Kind, DisplayName, LegalName, TaxIdentity, Active,
            new CustomerProfile(activity, employees));
        if (revised.IsFailure) return revised.Error!;
        return SourceSyncOutcome.Changed;
    }

    private void ApplyProfile(CustomerProfile profile, ChangeAuthor author)
    {
        if (!author.IsKeepinCrm)
        {
            ActivityTypeKeptByStaff |= profile.ActivityType != ActivityType;
            EmployeeCountKeptByStaff |= profile.EmployeeCount != EmployeeCount;
        }

        ActivityType = profile.ActivityType;
        EmployeeCount = profile.EmployeeCount;
    }
}
