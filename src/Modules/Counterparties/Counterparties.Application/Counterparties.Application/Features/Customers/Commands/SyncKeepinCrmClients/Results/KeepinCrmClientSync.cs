using Counterparties.Application.Abstractions.Customers.Staff;
using Counterparties.Application.Features.Customers.Shared.Responsibles;
using BuildingBlocks.Application.DomainEvents;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Mapping;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;

/// <summary>
/// Brings Brevi clients in line with KeepinCRM: a client is matched only by its KeepinCRM IDs (every one it holds, so a
/// merged client is not created again), new ones are created, a linked client missing from KeepinCRM is marked not used,
/// and nothing is written back. Each card takes KeepinCRM's creation date, contacts and notes (CP-002); details and
/// contacts changed in Brevi are kept. With <c>removeUnlinked</c> (the one-time transfer) Brevi clients without a
/// KeepinCRM link are deleted, except those that quotes or custom sewing use: these are hidden. A preview saves nothing.
/// </summary>
public sealed class KeepinCrmClientSync(
    IKeepinCrmClientSource source,
    ICustomerKeepinSyncStore store,
    KeepinCrmClientSyncSettings settings,
    ICustomerStaffLookup staff,
    TimeProvider timeProvider,
    IDomainEventSuppression domainEvents,
    ILogger<KeepinCrmClientSync> logger)
{
    public async Task<KeepinCrmClientSyncResult> RunAsync(bool dryRun, bool removeUnlinked, CancellationToken cancellationToken)
    {
        var snapshots = await source.GetAllAsync(cancellationToken);
        if (snapshots.Count == 0)
            throw new KeepinCrmClientsUnavailableException("KeepinCRM не повернув клієнтів. Дані в Brevi не змінено.");

        var now = timeProvider.GetUtcNow();
        var responsibles = new CustomerResponsibleMatcher(await staff.ListAsync(cancellationToken));
        var customers = await store.ListWithDetailsAsync(cancellationToken);
        var linked = new Dictionary<string, Customer>();
        var unlinked = new List<Customer>();
        foreach (var customer in customers)
        {
            var ids = KeepinCrmClientIdentity.IdsOf(customer);
            if (ids.Count == 0) unlinked.Add(customer);
            foreach (var id in ids) linked.TryAdd(id, customer);
        }

        var seen = new HashSet<string>();
        var created = new HashSet<Customer>();
        var cards = new Dictionary<Customer, KeepinCrmClientCard>();
        foreach (var snapshot in snapshots.Where(x => seen.Add(x.KeepinCrmId)))
        {
            if (!linked.TryGetValue(snapshot.KeepinCrmId, out var customer))
            {
                var fromLead = customers.FirstOrDefault(x => KeepinCrmClientIdentity.IsLead(x, snapshot.KeepinCrmId));
                var fresh = fromLead is null ? NewCustomer(snapshot) : Link(fromLead, snapshot.KeepinCrmId);
                if (fresh.IsFailure)
                {
                    Skip(snapshot.KeepinCrmId, fresh.Error!);
                    continue;
                }

                customer = fresh.Value;
                if (fromLead is null)
                {
                    store.Add(customer);
                    created.Add(customer);
                }

                unlinked.Remove(customer);
                linked[snapshot.KeepinCrmId] = customer;
            }

            if (!cards.TryGetValue(customer, out var card)) cards[customer] = card = new KeepinCrmClientCard(logger, responsibles);
            card.Apply(customer, snapshot, KeepinCrmClientIdentity.IdOf(customer) == snapshot.KeepinCrmId, now);
        }

        var existing = cards.Where(pair => !created.Contains(pair.Key)).Select(pair => pair.Value).ToArray();
        var updated = existing.Count(x => x.Changed);
        var deactivated = DeactivateMissing(linked, seen);
        var (deleted, hidden) = removeUnlinked && unlinked.Count > 0
            ? await RemoveUnlinkedAsync(unlinked, cancellationToken)
            : ([], []);

        // A sync is not an action of a person: «Журнал дій» does not list the clients it changes (ACT-001 R-08);
        // the cards' own history lines are not events and are saved.
        domainEvents.Suppress();
        if (!dryRun)
            await store.SaveAsync(now, cancellationToken);

        var result = new KeepinCrmClientSyncResult(!dryRun, snapshots.Count, created.Count, updated,
            existing.Length - updated, deactivated, deleted, hidden, dryRun ? null : now,
            cards.Values.Sum(x => x.KeptBreviEdits), snapshots.Count(x => x.CreatedAt is null));
        logger.LogInformation(
            "KeepinCRM clients sync (applied {Applied}): received {Received}, created {Created}, updated {Updated}, unchanged {Unchanged}, deactivated {Deactivated}, deleted {Deleted}, hidden in use {Hidden}, kept Brevi edits {Kept}, without created_at {WithoutCreatedAt}",
            result.Applied, result.Received, result.Created, updated, result.Unchanged, deactivated.Count, deleted.Count,
            hidden.Count, result.KeptBreviEdits, result.WithoutCreatedAt);
        return result;
    }

    private List<string> DeactivateMissing(Dictionary<string, Customer> linked, HashSet<string> seen)
    {
        var deactivated = new List<string>();
        foreach (var customer in linked.Values.Distinct())
        {
            var ids = KeepinCrmClientIdentity.IdsOf(customer);
            if (!customer.Active || ids.Count == 0 || ids.Any(seen.Contains)) continue;
            if (DeactivateLinked(customer, ids[0])) deactivated.Add($"{customer.DisplayName} (KeepinCRM {ids[0]})");
        }

        return deactivated;
    }

    private async Task<(List<string> Deleted, List<string> Hidden)> RemoveUnlinkedAsync(List<Customer> unlinked,
        CancellationToken cancellationToken)
    {
        var deleted = new List<string>();
        var hidden = new List<string>();
        var inUse = await store.ListInUseAsync(cancellationToken);
        foreach (var customer in unlinked)
        {
            if (inUse.Contains(customer.Id))
            {
                if (customer.Active) Deactivate(customer, customer.DisplayName);
                hidden.Add(customer.DisplayName);
            }
            else
            {
                store.Remove(customer);
                deleted.Add(customer.DisplayName);
            }
        }

        return (deleted, hidden);
    }

    /// <summary>A client KeepinCRM data breaks a Brevi rule for is left as it is and logged; the rest still syncs.</summary>
    private void Skip(string keepinCrmId, Error error) =>
        logger.LogWarning("KeepinCRM client {KeepinCrmId} skipped: {Code}", keepinCrmId, error.Code);

    /// <summary>Through the source rules, so a later return to KeepinCRM reactivates it; a Brevi-edited client directly.</summary>
    private bool DeactivateLinked(Customer customer, string keepinCrmId)
    {
        var synced = customer.SyncDetails(customer.Kind, customer.DisplayName, false);
        if (synced.IsFailure) Skip(keepinCrmId, synced.Error!);
        if (synced.IsSuccess && synced.Value == Domain.Customers.Sources.SourceSyncOutcome.Changed) return true;
        return synced.IsSuccess && Deactivate(customer, keepinCrmId);
    }

    private bool Deactivate(Customer customer, string label)
    {
        var revised = customer.Revise(ChangeAuthor.KeepinCrm, customer.Revision, customer.Kind, customer.DisplayName,
            customer.LegalName, customer.TaxIdentity, false);
        if (revised.IsFailure) Skip(label, revised.Error!);
        return revised.IsSuccess;
    }

    private DomainResult<Customer> NewCustomer(KeepinCrmClientSnapshot snapshot)
    {
        var target = KeepinCrmClientTarget.From(snapshot);
        var created = Customer.Create(target.Kind, target.Name, null, null, settings.Owner, ChangeAuthor.KeepinCrm);
        return created.IsFailure ? created : Link(created.Value, snapshot.KeepinCrmId);
    }

    /// <summary>The card becomes this KeepinCRM client: a new card, or the one its lead was turned into (LEAD-003 R-07).</summary>
    private static DomainResult<Customer> Link(Customer customer, string keepinCrmId)
    {
        var identity = KeepinCrmClientIdentity.Create(keepinCrmId);
        if (identity.IsFailure) return identity.Error!;
        var added = customer.AddExternalIdentity(identity.Value);
        return added.IsFailure ? added.Error! : customer;
    }
}
