using Counterparties.Application.Features.Customers.Shared.Responsibles;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Domain.Customers.Sources;

namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Mapping;

/// <summary>
/// Brings one Brevi client in line with one KeepinCRM client (CP-002): creation date, details (only from the client's
/// first KeepinCRM id), contacts, notes. Brevi edits are kept; a value Brevi cannot accept is skipped and logged.
/// </summary>
internal sealed class KeepinCrmClientCard(ILogger logger, CustomerResponsibleMatcher responsibles)
{
    public bool Changed { get; private set; }
    public int KeptBreviEdits { get; private set; }

    public void Apply(Customer customer, KeepinCrmClientSnapshot snapshot, bool ownsDetails, DateTimeOffset now)
    {
        if (snapshot.CreatedAt is { } createdAt && customer.KeepOriginalCreation(createdAt, now)) Changed = true;
        if (ownsDetails)
        {
            var client = KeepinCrmClientTarget.From(snapshot);
            Count(snapshot, customer.SyncDetails(client.Kind, client.Name, client.Active));
            if (snapshot.Profile is { } profile) SyncProfile(customer, snapshot, profile);
            if (KeepinCrmClientTarget.Clean(snapshot.ResponsibleName) is { } responsible)
                SyncResponsible(customer, snapshot, responsible);
        }

        var seen = new HashSet<string>();
        foreach (var contact in KeepinCrmContactTarget.ListFrom(snapshot))
        {
            seen.Add(contact.Key);
            Count(snapshot, customer.SyncContact(contact.Key, contact.Name, contact.Position, contact.Channels(), contact.IsMain));
        }

        var prefix = KeepinCrmClientIdentity.KeyPrefix(snapshot.KeepinCrmId);
        if (snapshot.Contacts is not null)
            foreach (var outcome in customer.RetireSourceContacts(prefix, seen))
                Count(outcome);

        foreach (var note in snapshot.Notes ?? [])
        {
            var kept = customer.KeepSourceNote(prefix + note.Key, note.Text, note.WrittenAt, note.Author);
            if (kept.IsFailure) Skip(snapshot, kept.Error!);
            else if (kept.Value) Changed = true;
        }
    }

    /// <summary>A «Кількість працівників» Brevi cannot accept is skipped; the activity is still taken (CP-002 R-09).</summary>
    private void SyncProfile(Customer customer, KeepinCrmClientSnapshot snapshot, KeepinCrmClientProfile source)
    {
        var profile = CustomerProfile.Create(KeepinCrmClientTarget.Clean(source.ActivityType), source.EmployeeCount);
        if (profile.IsFailure)
        {
            Skip(snapshot, profile.Error!);
            profile = CustomerProfile.Create(KeepinCrmClientTarget.Clean(source.ActivityType), null);
        }

        if (profile.IsFailure) Skip(snapshot, profile.Error!);
        else Count(snapshot, customer.SyncProfile(profile.Value));
    }

    /// <summary>
    /// The KeepinCRM responsible becomes the Brevi employee of the same name, else the name alone; a client KeepinCRM
    /// gives no responsible keeps its own (CP-002 R-10).
    /// </summary>
    private void SyncResponsible(Customer customer, KeepinCrmClientSnapshot snapshot, string name)
    {
        var member = responsibles.Find(name);
        var responsible = member is null
            ? CustomerResponsible.Create(null, name)
            : CustomerResponsible.Create(new BuildingBlocks.Domain.Identifiers.People.UserId(member.Id), member.Name);
        if (responsible.IsFailure) Skip(snapshot, responsible.Error!);
        else Count(snapshot, customer.SyncResponsible(responsible.Value));
    }

    private void Count(KeepinCrmClientSnapshot snapshot, DomainResult<SourceSyncOutcome> result)
    {
        if (result.IsFailure) Skip(snapshot, result.Error!);
        else Count(result.Value);
    }

    private void Count(SourceSyncOutcome outcome)
    {
        if (outcome == SourceSyncOutcome.Changed) Changed = true;
        if (outcome == SourceSyncOutcome.KeptBreviEdit) KeptBreviEdits++;
    }

    private void Skip(KeepinCrmClientSnapshot snapshot, Error error) =>
        logger.LogWarning("KeepinCRM client {KeepinCrmId}: a value was skipped: {Code}", snapshot.KeepinCrmId, error.Code);
}
