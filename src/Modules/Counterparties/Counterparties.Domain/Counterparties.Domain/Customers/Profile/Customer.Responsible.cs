using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Domain.Customers.Sources;

namespace Counterparties.Domain.Customers;

/// <summary>
/// «Відповідальний менеджер» (CP-002 R-10): changed with the card's details, filled from KeepinCRM until somebody
/// changes it in Brevi.
/// </summary>
public sealed partial class Customer
{
    public UserId? ResponsibleUserId { get; private set; }
    public string? ResponsibleName { get; private set; }

    /// <summary>What the sync last wrote into the responsible; null when it never did.</summary>
    public SourceFingerprint? ResponsibleSourceFingerprint { get; private set; }

    public CustomerResponsible Responsible => CustomerResponsible.Create(ResponsibleUserId, ResponsibleName).Value!;

    public DomainResult<SourceSyncOutcome> SyncResponsible(CustomerResponsible responsible)
    {
        var current = ResponsibleFingerprint(Responsible);
        var edited = ResponsibleSourceFingerprint is { } last
            ? last != current
            : ResponsibleUserId is not null || ResponsibleName is not null;
        var target = ResponsibleFingerprint(responsible);
        if (target == current)
        {
            ResponsibleSourceFingerprint = target;
            return SourceSyncOutcome.Unchanged;
        }

        if (edited) return SourceSyncOutcome.KeptBreviEdit;
        var revised = Revise(ChangeAuthor.KeepinCrm, Revision, Kind, DisplayName, LegalName, TaxIdentity, Active,
            responsible: responsible);
        if (revised.IsFailure) return revised.Error!;
        ResponsibleSourceFingerprint = target;
        return SourceSyncOutcome.Changed;
    }

    private void ApplyResponsible(CustomerResponsible responsible)
    {
        ResponsibleUserId = responsible.UserId;
        ResponsibleName = responsible.Name;
    }

    private static SourceFingerprint ResponsibleFingerprint(CustomerResponsible responsible) =>
        Sources.SourceFingerprint.Of("responsible", responsible.UserId?.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            responsible.Name);
}
