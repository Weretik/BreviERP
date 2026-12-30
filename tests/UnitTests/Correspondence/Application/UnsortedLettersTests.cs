using Ardalis.Result;
using Correspondence.Application.Features.Letters.Shared.Cards;
using UnitTests.Correspondence.Application.Support;
using static UnitTests.Correspondence.Application.Support.CorrespondenceTestHarness;
using static UnitTests.Correspondence.Domain.LetterFactsBuilder;

namespace UnitTests.Correspondence.Application;

/// <summary>«Нерозібрані листи»: only the mailbox owner sees and sorts them (MAIL-001 R-08, R-09).</summary>
public sealed class UnsortedLettersTests
{
    private CorrespondenceTestHarness _h = null!;

    [SetUp]
    public async Task SetUp()
    {
        _h = new CorrespondenceTestHarness();
        await _h.ConnectAsync();
        await _h.ConnectAsync(Nastia, "nastia@brevi.test", "nastia");
    }

    [TearDown]
    public void TearDown() => _h.Dispose();

    [Test]
    public async Task SC07_only_the_owner_sees_opens_and_sorts_a_letter()
    {
        var client = _h.Customers.Add("Альфа", "a@x.ua");
        _h.Gmail.Put("vadym", Received("g1", "stranger@x.ua"));
        await _h.SyncAsync();
        var id = (await _h.UnsortedAsync(Vadym)).Items.Single().Letter.Id;
        var card = new CardTarget(client.PublicId, null);

        Assert.That((await _h.UnsortedAsync(Nastia)).Total, Is.Zero);
        Assert.That((await _h.UnsortedAsync(Admin.UserId)).Total, Is.Zero, "an administrator too");
        Assert.That((await _h.OpenUnsortedAsync(id, Nastia)).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.AttachAsync(id, card, Nastia)).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.HideAsync(Nastia, id)).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.OpenUnsortedAsync(id, Vadym)).IsSuccess, Is.True);
    }

    [Test]
    public async Task SC06_a_letter_both_managers_have_shows_once_and_either_sorts_it()
    {
        var client = _h.Customers.Add("Альфа", "a@x.ua");
        _h.Gmail.Put("vadym", Received("v1", "new@x.ua", messageId: "<m@x>"));
        _h.Gmail.Put("nastia", Received("n1", "new@x.ua", "vadym@brevi.test", "<m@x>"));
        await _h.SyncAsync();
        var id = (await _h.UnsortedAsync(Vadym)).Items.Single().Letter.Id;
        Assert.That((await _h.UnsortedAsync(Nastia)).Items.Single().Letter.Id, Is.EqualTo(id));

        await _h.AttachAsync(id, new CardTarget(client.PublicId, null), Nastia);

        Assert.That((await _h.UnsortedAsync(Vadym)).Total, Is.Zero);
        Assert.That((await _h.CustomerLettersAsync(client)).Value.Items.Single().Managers,
            Is.EqualTo(new[] { "Анастасія", "Вадим" }));
    }

    [Test]
    public async Task SC10_an_attached_letter_is_returned_and_unsorted_again()
    {
        var lead = _h.Leads.Add("Лід");
        _h.Gmail.Put("vadym", Received("g1", "new@x.ua"));
        await _h.SyncAsync();
        var id = (await _h.UnsortedAsync()).Items.Single().Letter.Id;
        var card = new CardTarget(null, lead.Id.Value);

        await _h.AttachAsync(id, card);
        Assert.That((await _h.AttachAsync(id, card)).IsSuccess, Is.True, "a repeat changes nothing");
        Assert.That((await _h.OpenAsync(id, card, new(Vadym, false))).Value.CanReturn, Is.True);
        Assert.That((await _h.OpenAsync(id, card, new(Nastia, false))).Value.CanReturn, Is.False);
        Assert.That((await _h.HideAsync(Vadym, id)).Status, Is.EqualTo(ResultStatus.Conflict));

        await _h.ReturnLettersAsync(Vadym, id);
        Assert.That((await _h.UnsortedAsync()).Total, Is.EqualTo(1));
        Assert.That((await _h.LeadLettersAsync(lead)).Value.Total, Is.Zero);
    }

    [Test]
    public async Task Hidden_letters_leave_the_list_and_come_back()
    {
        _h.Gmail.Put("vadym", Received("g1", "news@shop.ua"), Received("g2", "ads@shop.ua"));
        await _h.SyncAsync();
        var ids = (await _h.UnsortedAsync()).Items.Select(x => x.Letter.Id).ToArray();

        await _h.HideAsync(Vadym, ids);
        Assert.That((await _h.UnsortedAsync()).Total, Is.Zero);
        Assert.That((await _h.UnsortedAsync(hidden: true)).Total, Is.EqualTo(2));

        await _h.ReturnLettersAsync(Vadym, ids[0]);
        Assert.That((await _h.UnsortedAsync()).Items.Single().Letter.Id, Is.EqualTo(ids[0]));
    }

    [Test]
    public async Task A_new_card_takes_its_letters_out_of_the_list_by_itself()
    {
        _h.Gmail.Put("vadym", Received("g1", "new@x.ua"));
        await _h.SyncAsync();

        var client = _h.Customers.Add("Нова", "new@x.ua");

        Assert.That((await _h.UnsortedAsync()).Total, Is.Zero);
        Assert.That((await _h.CustomerLettersAsync(client)).Value.Total, Is.EqualTo(1));
    }

    [Test]
    public async Task Letters_between_colleagues_are_nowhere()
    {
        _h.Gmail.Put("vadym", Sent("g1", "vadym@brevi.test", ["nastia@brevi.test"]));
        await _h.SyncAsync();

        Assert.That((await _h.UnsortedAsync()).Total, Is.Zero);
    }

    [Test]
    public async Task A_letter_is_attached_only_to_a_card_that_exists_and_is_active()
    {
        var closed = _h.Customers.Add(new TestClient(4, Guid.NewGuid(), "Закрито", [], Active: false));
        _h.Gmail.Put("vadym", Received("g1", "new@x.ua"));
        await _h.SyncAsync();
        var id = (await _h.UnsortedAsync()).Items.Single().Letter.Id;

        Assert.That((await _h.AttachAsync(id, new CardTarget(closed.PublicId, null))).Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That((await _h.AttachAsync(id, new CardTarget(null, 404))).Status, Is.EqualTo(ResultStatus.NotFound));
    }
}
