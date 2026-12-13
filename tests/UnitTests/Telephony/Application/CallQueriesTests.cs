using Ardalis.Result;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Application.Features.Calls.Queries.GetCallRecording;
using Telephony.Application.Features.Calls.Queries.GetCustomerCalls;
using Telephony.Application.Features.Sync.Queries.GetTelephonyStatus;
using Telephony.Domain.Calls.Enums;
using UnitTests.Telephony.Domain;
using static UnitTests.Telephony.Application.TelephonyTestHarness;

namespace UnitTests.Telephony.Application;

/// <summary>The client card tab «Дзвінки», «Слухати» and the Binotel status (TEL-001 R-06, R-07, R-08, R-10).</summary>
public sealed class CallQueriesTests
{
    private static readonly Guid Client = Guid.NewGuid();
    private TelephonyTestHarness _harness = null!;

    [SetUp]
    public async Task SetUp()
    {
        _harness = new TelephonyTestHarness();
        _harness.Customers.Phones[Client] = ["+380 50 469 86 75", "067-111-22-33"];
        await _harness.RecordAsync(CallTests.Facts(id: 1, external: "0504698675", start: Now.AddHours(-3)));
        await _harness.RecordAsync(CallTests.Facts(id: 2, external: "380671112233", disposition: "NOANSWER", talk: 0,
            internalNumber: "902", employee: "Binotel Ігор", start: Now.AddHours(-2)));
        await _harness.RecordAsync(CallTests.Facts(id: 3, direction: CallDirection.Outgoing, external: "0671112233",
            start: Now.AddHours(-1)));
        await _harness.RecordAsync(CallTests.Facts(id: 4, external: "0991234567", start: Now.AddMinutes(-5)));
        await using var db = _harness.NewContext();
        db.InternalLines.Add(global::Telephony.Domain.Lines.InternalLine.Create("901",
            new BuildingBlocks.Domain.Identifiers.People.UserId(7), "Олена Коваль", Now).Value);
        await db.SaveChangesAsync();
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private async Task<Result<CustomerCallsDto>> CallsAsync(GetCustomerCallsQuery query)
    {
        await using var db = _harness.NewContext();
        return await new GetCustomerCallsHandler(_harness.Customers, _harness.Settings, db).Handle(query, CancellationToken.None);
    }

    private async Task<Result<CallRecordingDto>> RecordingAsync(Guid id)
    {
        await using var db = _harness.NewContext();
        return await new GetCallRecordingHandler(db, _harness.Settings, _harness.Binotel)
            .Handle(new GetCallRecordingQuery(id), CancellationToken.None);
    }

    [Test]
    public async Task The_tab_shows_calls_of_every_contact_phone_newest_first_whatever_the_format()
    {
        var page = (await CallsAsync(new GetCustomerCallsQuery(Client))).Value;

        Assert.Multiple(() =>
        {
            Assert.That(page.Total, Is.EqualTo(3));
            Assert.That(page.Items.Select(x => x.Direction), Is.EqualTo(new[] { "outgoing", "incoming", "incoming" }));
            Assert.That(page.Items[1].Missed, Is.True);
            Assert.That(page.Items[1].Outcome, Is.EqualTo("noAnswer"));
            Assert.That(page.Items[2].HasRecording, Is.True);
            Assert.That(page.Connected, Is.True);
            Assert.That(page.HasPhones, Is.True);
        });
    }

    [Test]
    public async Task The_manager_is_the_staff_member_of_the_internal_number_else_binotels_name()
    {
        var page = (await CallsAsync(new GetCustomerCallsQuery(Client))).Value;

        Assert.Multiple(() =>
        {
            Assert.That(page.Items[2].ManagerName, Is.EqualTo("Олена Коваль"));
            Assert.That(page.Items[1].ManagerName, Is.EqualTo("Binotel Ігор"));
        });
    }

    [TestCase(CallKind.Incoming, new[] { "incoming", "incoming" })]
    [TestCase(CallKind.Outgoing, new[] { "outgoing" })]
    [TestCase(CallKind.Missed, new[] { "incoming" })]
    public async Task Kinds_filter_the_calls(CallKind kind, string[] directions) =>
        Assert.That((await CallsAsync(new GetCustomerCallsQuery(Client, kind))).Value.Items.Select(x => x.Direction),
            Is.EqualTo(directions));

    [Test]
    public async Task Pages_follow_the_order()
    {
        var second = (await CallsAsync(new GetCustomerCallsQuery(Client, Page: 2, PageSize: 2))).Value;

        Assert.Multiple(() =>
        {
            Assert.That(second.Total, Is.EqualTo(3));
            Assert.That(second.Items.Select(x => x.Outcome), Is.EqualTo(new[] { "answered" }));
        });
    }

    [Test]
    public async Task An_unknown_client_is_not_found_and_a_client_without_phones_says_so()
    {
        var other = Guid.NewGuid();
        _harness.Customers.Phones[other] = ["ab"];

        var unknown = await CallsAsync(new GetCustomerCallsQuery(Guid.NewGuid()));
        var noPhones = (await CallsAsync(new GetCustomerCallsQuery(other))).Value;

        Assert.Multiple(() =>
        {
            Assert.That(unknown.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(noPhones.HasPhones, Is.False);
            Assert.That(noPhones.Items, Is.Empty);
        });
    }

    [Test]
    public async Task Without_binotel_the_tab_says_it_is_not_connected()
    {
        _harness.Settings.ApiConfigured = false;
        _harness.Settings.WebhookConfigured = false;

        Assert.That((await CallsAsync(new GetCustomerCallsQuery(Client))).Value.Connected, Is.False);
    }

    [Test]
    public async Task Listen_asks_binotel_for_a_fresh_link_of_an_answered_call()
    {
        var answered = (await CallsAsync(new GetCustomerCallsQuery(Client))).Value.Items[2];

        var result = await RecordingAsync(answered.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Url, Is.EqualTo("https://records.binotel.com/1.mp3"));
            Assert.That(_harness.Binotel.RecordingsAsked.Single().Value, Is.EqualTo(1L));
        });
    }

    [Test]
    public async Task Listen_answers_each_problem_with_its_status()
    {
        var items = (await CallsAsync(new GetCustomerCallsQuery(Client))).Value.Items;
        var missed = await RecordingAsync(items[1].Id);
        var unknown = await RecordingAsync(Guid.NewGuid());
        _harness.Binotel.Recording = new BinotelRecordingRead(null, null);
        var noLink = await RecordingAsync(items[2].Id);
        _harness.Binotel.Recording = BinotelRecordingRead.Unavailable("Binotel недоступний.");
        var down = await RecordingAsync(items[2].Id);
        _harness.Settings.ApiConfigured = false;
        var notConnected = await RecordingAsync(items[2].Id);

        Assert.Multiple(() =>
        {
            Assert.That(missed.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(unknown.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(noLink.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(down.Status, Is.EqualTo(ResultStatus.Unavailable));
            Assert.That(notConnected.Errors, Does.Contain(GetCallRecordingHandler.NotConnected));
            Assert.That(_harness.Binotel.RecordingsAsked, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task The_status_says_what_is_set_up_and_how_far_calls_are_loaded()
    {
        await _harness.SyncAsync(maxWindows: 2);
        _harness.Settings.WebhookConfigured = false;

        await using var db = _harness.NewContext();
        var status = await new GetTelephonyStatusHandler(db, _harness.Settings)
            .Handle(new GetTelephonyStatusQuery(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(status.ApiConfigured, Is.True);
            Assert.That(status.WebhookConfigured, Is.False);
            Assert.That(status.RecentUntil, Is.EqualTo(Now));
            Assert.That(status.HistoryComplete, Is.False);
            Assert.That(status.LastError, Is.Null);
            Assert.That(status.CallCount, Is.EqualTo(4));
        });
    }
}
