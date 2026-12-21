using Counterparties.Domain.Customers.Contacts;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using Counterparties.Domain.Customers.ExternalIdentities;
using Counterparties.Domain.Customers.History;
using BuildingBlocks.Domain.Identifiers.People;
using static UnitTests.Counterparties.Customers.KeepinCrm.ClientSync.KeepinCrmClientSyncFixture;

namespace UnitTests.Counterparties.Customers.KeepinCrm.ClientSync;

/// <summary>The whole KeepinCRM card: creation date, contact persons, notes, Brevi edits, no duplicates (CP-002).</summary>
[TestFixture]
public sealed class KeepinCrmClientCardSyncTests
{
    private static readonly DateTimeOffset Created = new(2021, 5, 6, 8, 30, 0, TimeSpan.Zero);

    private static KeepinCrmClientSnapshot FullCard(string id = "10", string company = "ТОВ «Квітка»") =>
        new(id, company, "Олена Петрівна", ["0671234567", "+380 50 111 22 33"], ["office@kvitka.ua"], false,
            Created,
            [
                new KeepinCrmContactSnapshot("1", "Іван Сидоренко", "Завгосп", ["0631112233"], []),
                new KeepinCrmContactSnapshot("2", "Марія", null, ["0932223344", "0932223355"], ["m@kvitka.ua"]),
                new KeepinCrmContactSnapshot("3", "Олена Петрівна", null, ["0987776655"], []),
            ],
            [
                new KeepinCrmNoteSnapshot("comment", "Постійний клієнт з 2021", Created, null),
                new KeepinCrmNoteSnapshot("note:501", "Дзвонити після обіду", Created.AddDays(10), "Менеджер Аня"),
                new KeepinCrmNoteSnapshot("note:502", "Хочуть знижку", Created.AddDays(20), null),
                new KeepinCrmNoteSnapshot("fields", "Джерело: Виставка\nРегіон: Київ", null, null),
            ]);

    [Test]
    public async Task A_new_client_gets_the_KeepinCRM_date_every_contact_person_and_every_note()
    {
        var store = new Store([]);

        var result = await Sync(store, FullCard()).RunAsync(false, false, CancellationToken.None);

        var customer = store.Added.Single();
        Assert.Multiple(() =>
        {
            Assert.That((result.Created, result.WithoutCreatedAt), Is.EqualTo((1, 0)));
            Assert.That(customer.CreatedAt, Is.EqualTo(Created));
            var main = customer.Contacts.Single(x => x.SourceKey == "keepincrm:10:client");
            Assert.That((main.Name, main.IsPrimary), Is.EqualTo(("Олена Петрівна", true)));
            Assert.That(main.Channels.Select(x => x.NormalizedValue),
                Is.EquivalentTo(new[] { "0671234567", "380501112233", "OFFICE@KVITKA.UA", "0987776655" }));
            var ivan = customer.Contacts.Single(x => x.SourceKey == "keepincrm:10:contact:1");
            Assert.That((ivan.Name, ivan.Position, ivan.IsPrimary), Is.EqualTo(("Іван Сидоренко", "Завгосп", false)));
            Assert.That(ivan.Channels.Single().NormalizedValue, Is.EqualTo("0631112233"));
            Assert.That(customer.Contacts.Single(x => x.Name == "Марія").Channels, Has.Count.EqualTo(3));
            Assert.That(customer.Contacts, Has.Count.EqualTo(3));
            Assert.That(customer.Notes.Select(x => x.SourceKey), Is.EquivalentTo(new[]
            {
                "keepincrm:10:comment", "keepincrm:10:note:501", "keepincrm:10:note:502", "keepincrm:10:fields"
            }));
            Assert.That(customer.Notes.Single(x => x.SourceKey == "keepincrm:10:note:501").AuthorName, Is.EqualTo("Менеджер Аня"));
            Assert.That(customer.RecordedChanges.Select(x => (x.Action, x.AuthorUserId)),
                Has.Exactly(1).EqualTo((CustomerChangeActions.Imported, (int?)null)));
        });
    }

    [Test]
    public async Task An_existing_client_gets_the_earlier_KeepinCRM_creation_date()
    {
        var customer = Linked(1, "10", "ТОВ «Квітка»");
        var transferDate = customer.CreatedAt;

        await Sync(new Store([customer]), FullCard()).RunAsync(false, false, CancellationToken.None);

        Assert.That((customer.CreatedAt, transferDate > Created), Is.EqualTo((Created, true)));
    }

    [Test]
    public async Task Edits_made_in_Brevi_are_not_overwritten_but_untouched_contacts_still_update()
    {
        var customer = Linked(1, "10", "ТОВ «Квітка»");
        var store = new Store([customer]);
        await Sync(store, FullCard()).RunAsync(false, false, CancellationToken.None);
        var manager = ChangeAuthor.Staff(new UserId(7));
        customer.Revise(manager, customer.Revision, "organization", "Квітка (опт)", null, null, true);
        var ivan = customer.Contacts.Single(x => x.Name == "Іван Сидоренко");
        customer.SaveContact(manager, customer.Revision, ivan.PublicId, "Іван Сидоренко", "Завгосп", true, false,
            [CustomerChannel.Create("phone", "0500000001").Value]);

        var changed = FullCard(company: "ТОВ «Квітка-Нова»") with
        {
            Contacts =
            [
                new KeepinCrmContactSnapshot("1", "Іван Сидоренко", "Завгосп", ["0631119999"], []),
                new KeepinCrmContactSnapshot("2", "Марія", "Бухгалтер", ["0932223344"], []),
            ],
        };
        var result = await Sync(store, changed).RunAsync(false, false, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(customer.DisplayName, Is.EqualTo("Квітка (опт)"));
            Assert.That(ivan.Channels.Single().NormalizedValue, Is.EqualTo("0500000001"));
            Assert.That(customer.Contacts.Single(x => x.Name == "Марія").Position, Is.EqualTo("Бухгалтер"));
            Assert.That(result.KeptBreviEdits, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task The_same_card_twice_changes_nothing_and_a_merged_client_is_not_created_again()
    {
        var survivor = Linked(1, "10", "ТОВ «Квітка»");
        survivor.AddExternalIdentity(CustomerExternalIdentity.Create("keepincrm", "client", "11").Value);
        var store = new Store([survivor]);
        var cards = new[] { FullCard(), FullCard("11", "Квітка дубль") };
        await Sync(store, cards).RunAsync(false, false, CancellationToken.None);
        var revision = survivor.Revision;
        var lines = survivor.RecordedChanges.Count;
        var notes = survivor.Notes.Count;

        var again = await Sync(store, cards).RunAsync(false, false, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(store.Added, Is.Empty);
            Assert.That(survivor.DisplayName, Is.EqualTo("ТОВ «Квітка»"));
            Assert.That(survivor.Notes.Count(x => x.SourceKey!.StartsWith("keepincrm:11:")), Is.EqualTo(4));
            Assert.That((again.Created, again.Updated, again.Unchanged), Is.EqualTo((0, 0, 1)));
            Assert.That((survivor.Revision, survivor.RecordedChanges.Count, survivor.Notes.Count),
                Is.EqualTo((revision, lines, notes)));
        });
    }
}
