using Ardalis.Result;
using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Domain.Letters.Enums;
using UnitTests.Correspondence.Application.Support;
using static UnitTests.Correspondence.Domain.LetterFactsBuilder;

namespace UnitTests.Correspondence.Application;

/// <summary>The tab «Листування» of client and lead cards (MAIL-001 R-04–R-07).</summary>
public sealed class CardLettersTests
{
    private CorrespondenceTestHarness _h = null!;

    [SetUp]
    public async Task SetUp()
    {
        _h = new CorrespondenceTestHarness();
        await _h.ConnectAsync();
    }

    [TearDown]
    public void TearDown() => _h.Dispose();

    private async Task ReadAsync(params global::Correspondence.Domain.Letters.ValueObjects.LetterFacts[] letters)
    {
        _h.Gmail.Put("vadym", letters);
        await _h.SyncAsync();
    }

    [Test]
    public async Task SC01_a_letter_to_one_address_of_a_lead_and_a_reply_from_the_other_are_in_its_card()
    {
        var lead = _h.Leads.Add("Нова швачка", "first@lead.ua", "second@lead.ua");
        await ReadAsync(Sent("g1", "vadym@brevi.test", ["first@lead.ua"]),
            Received("g2", "Second@Lead.ua", at: SentAt.AddHours(1)), Received("g3", "other@x.ua"));

        var page = (await _h.LeadLettersAsync(lead)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(page.Items.Select(x => x.Direction), Is.EqualTo(new[] { "incoming", "outgoing" }), "newest first");
            Assert.That(page.Items[0].Correspondents.Single().Address, Is.EqualTo("second@lead.ua"));
            Assert.That(page.Items[0].Managers, Is.EqualTo(new[] { "Вадим" }));
            Assert.That((page.Total, page.HasAddresses, page.Connected), Is.EqualTo((2, true, true)));
        });
    }

    [Test]
    public async Task SC03_the_letters_of_a_lead_are_in_the_card_of_the_client_it_became()
    {
        var lead = _h.Leads.Add("Нова швачка", "a@lead.ua");
        await ReadAsync(Received("g1", "a@lead.ua"));
        var client = _h.Customers.Add("ТОВ «Нова швачка»");

        _h.Leads.Replace(lead with { CustomerPublicId = client.PublicId, Open = false });

        Assert.That((await _h.CustomerLettersAsync(client)).Value.Total, Is.EqualTo(1));
        Assert.That((await _h.LeadLettersAsync(lead)).Value.Total, Is.EqualTo(1), "the lead card keeps showing them");
        Assert.That((await _h.UnsortedAsync()).Total, Is.Zero);
    }

    [Test]
    public async Task A_lead_and_a_client_with_one_keepin_card_are_one_company()
    {
        var lead = _h.Leads.Add("Швачка", "a@lead.ua");
        _h.Leads.Replace(lead with { KeepinId = "55" });
        var client = _h.Customers.Add(new TestClient(9, Guid.NewGuid(), "ТОВ «Швачка»", ["a@lead.ua"], KeepinId: "55"));
        await ReadAsync(Received("g1", "a@lead.ua"));

        Assert.That((await _h.CustomerLettersAsync(client)).Value.Total, Is.EqualTo(1));
        Assert.That((await _h.UnsortedAsync()).Total, Is.Zero);
    }

    [Test]
    public async Task SC04_an_address_of_two_companies_puts_the_letter_in_neither_card()
    {
        var one = _h.Customers.Add("Альфа", "shared@x.ua");
        var two = _h.Customers.Add("Бета", "shared@x.ua");
        await ReadAsync(Received("g1", "shared@x.ua"));

        Assert.That((await _h.CustomerLettersAsync(one)).Value.Total, Is.Zero);
        Assert.That((await _h.CustomerLettersAsync(two)).Value.Total, Is.Zero);
        var unsorted = (await _h.UnsortedAsync()).Items.Single();
        Assert.That(unsorted.Cards.Select(x => x.Name), Is.EqualTo(new[] { "Альфа", "Бета" }));

        await _h.AttachAsync(unsorted.Letter.Id, new CardTarget(two.PublicId, null));
        Assert.That((await _h.CustomerLettersAsync(one)).Value.Total, Is.Zero);
        Assert.That((await _h.CustomerLettersAsync(two)).Value.Items.Single().Attached, Is.True);
        Assert.That((await _h.UnsortedAsync()).Total, Is.Zero);
    }

    [Test]
    public async Task An_active_card_keeps_the_address_a_closed_one_also_has()
    {
        var active = _h.Customers.Add("Діє", "a@x.ua");
        _h.Customers.Add(new TestClient(9, Guid.NewGuid(), "Закрито", ["a@x.ua"], Active: false));
        await ReadAsync(Received("g1", "a@x.ua"));

        Assert.That((await _h.CustomerLettersAsync(active)).Value.Total, Is.EqualTo(1));
    }

    [Test]
    public async Task SC05_two_addresses_of_one_client_show_the_letter_once_and_two_clients_never()
    {
        var one = _h.Customers.Add("Альфа", "a@x.ua", "b@x.ua");
        _h.Customers.Add("Бета", "c@y.ua");
        await ReadAsync(Sent("g1", "vadym@brevi.test", ["a@x.ua", "b@x.ua"]),
            Sent("g2", "vadym@brevi.test", ["a@x.ua", "c@y.ua"]));

        Assert.That((await _h.CustomerLettersAsync(one)).Value.Total, Is.EqualTo(1));
        Assert.That((await _h.UnsortedAsync()).Items.Single().Cards, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task An_unknown_address_beside_a_client_does_not_hide_the_letter()
    {
        var client = _h.Customers.Add("Альфа", "a@x.ua");
        await ReadAsync(Sent("g1", "vadym@brevi.test", ["a@x.ua", "accountant@unknown.ua"]));

        Assert.That((await _h.CustomerLettersAsync(client)).Value.Total, Is.EqualTo(1));
        Assert.That((await _h.UnsortedAsync()).Total, Is.Zero);
    }

    [Test]
    public async Task SC08_a_card_the_manager_may_not_open_shows_no_list_letter_or_file()
    {
        var client = _h.Customers.Add(new TestClient(1, Guid.NewGuid(), "Альфа", ["a@x.ua"], OwnerId: CorrespondenceTestHarness.Nastia));
        await ReadAsync(Received("g1", "a@x.ua"));
        var card = new CardTarget(client.PublicId, null);
        var id = (await _h.CustomerLettersAsync(client)).Value.Items.Single().Id;
        var stranger = new CardReader(CorrespondenceTestHarness.Vadym, false);

        Assert.That((await _h.CustomerLettersAsync(client, stranger)).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.OpenAsync(id, card, stranger)).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.FileAsync(id, "1", card, stranger)).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.OpenAsync(id, card, new CardReader(CorrespondenceTestHarness.Nastia, false))).Value.Body,
            Is.EqualTo("Добрий день!"));
    }

    [Test]
    public async Task A_letter_opens_only_from_a_card_that_shows_it()
    {
        var one = _h.Customers.Add("Альфа", "a@x.ua");
        var two = _h.Customers.Add("Бета", "b@y.ua");
        await ReadAsync(Received("g1", "a@x.ua"));
        var id = (await _h.CustomerLettersAsync(one)).Value.Items.Single().Id;

        Assert.That((await _h.OpenAsync(id, new CardTarget(two.PublicId, null))).Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public async Task The_direction_filter_and_a_card_without_addresses()
    {
        var client = _h.Customers.Add("Альфа", "a@x.ua");
        var empty = _h.Customers.Add("Без пошти");
        await ReadAsync(Received("g1", "a@x.ua"), Sent("g2", "vadym@brevi.test", ["a@x.ua"]));

        var outgoing = (await _h.CustomerLettersAsync(client, direction: LetterDirection.Outgoing)).Value;
        Assert.That(outgoing.Items.Single().Subject, Is.EqualTo("Комерційна пропозиція"));
        Assert.That((await _h.CustomerLettersAsync(empty)).Value.HasAddresses, Is.False);
    }
}
