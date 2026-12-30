using Counterparties.Domain.Customers.Leads;
using Counterparties.Domain.Customers.History;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using static UnitTests.Counterparties.Customers.KeepinCrm.ClientSync.KeepinCrmClientSyncFixture;

namespace UnitTests.Counterparties.Customers.KeepinCrm.ClientSync;

/// <summary>KeepinCRM → Brevi clients (CRM-KC): match by KeepinCRM ID, hide missing, transfer deletes unlinked.</summary>
[TestFixture]
public sealed class KeepinCrmClientSyncTests
{
    [Test]
    public async Task Sync_creates_updates_by_id_and_hides_linked_clients_missing_from_KeepinCRM()
    {
        var renamed = Linked(1, "10", "ТОВ Старе");
        var missing = Linked(2, "11", "ТОВ Зникле");
        var manual = Unlinked(3, "Ручний клієнт");
        var store = new Store([renamed, missing, manual]);

        var result = await Sync(store,
                Client("10", "ТОВ Нове", "Олена", ["+380 67 123 45 67", "bad"]),
                Client("12", null, "Петро Іваненко", ["0501112233"]),
                Client("13", "Архівна", archived: true))
            .RunAsync(dryRun: false, removeUnlinked: false, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That((result.Applied, result.Received, result.Created, result.Updated, result.Unchanged),
                Is.EqualTo((true, 3, 2, 1, 0)));
            Assert.That(renamed.DisplayName, Is.EqualTo("ТОВ Нове"));
            var contact = renamed.Contacts.Single();
            Assert.That((contact.Name, contact.SourceKey, contact.IsPrimary), Is.EqualTo(("Олена", "keepincrm:10:client", true)));
            Assert.That(contact.Channels.Select(x => x.NormalizedValue), Is.EqualTo(new[] { "380671234567" }));
            Assert.That(missing.Active, Is.False);
            Assert.That(result.Deactivated, Is.EqualTo(new[] { "ТОВ Зникле (KeepinCRM 11)" }));
            Assert.That(manual.Active, Is.True);
            Assert.That(store.Removed, Is.Empty);
            var person = store.Added.Single(x => KeepinCrmClientIdentity.IdOf(x) == "12");
            Assert.That((person.Kind, person.DisplayName, person.OwnerId), Is.EqualTo(("person", "Петро Іваненко", Owner)));
            Assert.That(store.Added.Single(x => KeepinCrmClientIdentity.IdOf(x) == "13").Active, Is.False);
            Assert.That(store.Saves, Is.EqualTo(1));
            Assert.That((result.SyncedAt, store.SyncedAt), Is.EqualTo(((DateTimeOffset?)Now, (DateTimeOffset?)Now)));
        });
    }

    [Test]
    public async Task Repeating_the_same_data_changes_nothing()
    {
        var customer = Linked(1, "10", "ТОВ Нове");
        var store = new Store([customer]);
        var client = Client("10", "ТОВ Нове", "Олена", ["0671234567"]);
        await Sync(store, client).RunAsync(false, false, CancellationToken.None);
        var revision = customer.Revision;

        var again = await Sync(store, client).RunAsync(false, false, CancellationToken.None);

        Assert.That((again.Updated, again.Unchanged, customer.Revision), Is.EqualTo((0, 1, revision)));
    }

    [Test]
    public async Task Transfer_deletes_unlinked_clients_but_hides_those_quotes_use_and_preview_saves_nothing()
    {
        var unused = Unlinked(3, "Старий без КП");
        var quoted = Unlinked(4, "Старий з КП");
        var store = new Store([unused, quoted], inUse: 4);

        var preview = await Sync(store, Client("10", "ТОВ Нове"))
            .RunAsync(dryRun: true, removeUnlinked: true, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That((preview.Applied, preview.SyncedAt), Is.EqualTo((false, (DateTimeOffset?)null)));
            Assert.That(preview.Deleted, Is.EqualTo(new[] { "Старий без КП" }));
            Assert.That(preview.HiddenInUse, Is.EqualTo(new[] { "Старий з КП" }));
            Assert.That(store.Removed, Is.EqualTo(new[] { unused }));
            Assert.That(quoted.Active, Is.False);
            Assert.That(store.Saves, Is.Zero);
        });
    }

    [Test]
    public void Empty_KeepinCRM_answer_changes_nothing()
    {
        var store = new Store([Unlinked(3, "Старий")]);

        _ = Assert.ThrowsAsync<KeepinCrmClientsUnavailableException>(() =>
            Sync(store).RunAsync(false, true, CancellationToken.None));
        Assert.That((store.Removed.Count, store.Saves), Is.EqualTo((0, 0)));
    }

    [Test]
    public async Task A_card_made_from_a_KeepinCRM_lead_becomes_that_client_instead_of_a_second_card()
    {
        // LEAD-003 SC-08: before KeepinCRM makes the lead a client, the card stays in use.
        var card = Unlinked(5, "Ромашка");
        card.AcceptLead(ChangeAuthor.Staff(Owner), LeadOrigin.Create(41, 7).Value, "Ромашка", "Ромашка", [], null, Now);
        var store = new Store([card]);

        var before = await Sync(store, Client("8", "Інша")).RunAsync(false, false, default);
        Assert.That(card.Active, Is.True);
        Assert.That(before.Created, Is.EqualTo(1));

        var after = await Sync(store, Client("8", "Інша"), Client("7", "Ромашка")).RunAsync(false, false, default);

        Assert.Multiple(() =>
        {
            Assert.That(after.Created, Is.Zero);
            Assert.That(store.Added.Select(x => x.DisplayName), Is.EqualTo(new[] { "Інша" }));
            Assert.That(KeepinCrmClientIdentity.IdsOf(card), Is.EqualTo(new[] { "7" }));
        });
    }
}
