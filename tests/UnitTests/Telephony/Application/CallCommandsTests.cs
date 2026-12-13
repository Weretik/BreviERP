using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Domain.Calls;
using Telephony.Domain.Calls.Enums;
using Telephony.Domain.Sync;
using UnitTests.Telephony.Domain;
using static UnitTests.Telephony.Application.TelephonyTestHarness;

namespace UnitTests.Telephony.Application;

/// <summary>The webhook call and the steps of «Дзвінки Binotel» (TEL-001 R-02, R-03, R-04).</summary>
public sealed class CallCommandsTests
{
    private TelephonyTestHarness _harness = null!;

    [SetUp]
    public void SetUp() => _harness = new TelephonyTestHarness();

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private async Task<List<Call>> CallsAsync()
    {
        await using var db = _harness.NewContext();
        return await db.Calls.AsNoTracking().OrderBy(x => x.StartedAt).ToListAsync();
    }

    private static BinotelCallsRead Read(params CallFacts[] calls) => new(calls, [], null);

    [Test]
    public async Task A_webhook_call_is_saved_once_and_a_repeat_writes_nothing()
    {
        var first = await _harness.RecordAsync(CallTests.Facts(id: 5));
        var repeat = await _harness.RecordAsync(CallTests.Facts(id: 5));

        Assert.Multiple(async () =>
        {
            Assert.That(first.Value.Added, Is.True);
            Assert.That(repeat.Value.Added, Is.False);
            Assert.That((await CallsAsync()).Select(x => x.BinotelCallId.Value), Is.EqualTo(new[] { 5L }));
        });
    }

    [Test]
    public async Task A_later_webhook_of_the_same_call_refreshes_it()
    {
        await _harness.RecordAsync(CallTests.Facts(id: 5, disposition: "NOANSWER", talk: 0));
        var refreshed = await _harness.RecordAsync(CallTests.Facts(id: 5, disposition: "ANSWER", talk: 40));

        var call = (await CallsAsync()).Single();
        Assert.Multiple(() =>
        {
            Assert.That(refreshed.Value.Added, Is.False);
            Assert.That(call.Outcome, Is.EqualTo(CallOutcome.Answered));
            Assert.That(call.TalkSeconds, Is.EqualTo(40));
        });
    }

    [Test]
    public async Task A_call_breaking_the_rules_is_invalid_and_not_saved()
    {
        var result = await _harness.RecordAsync(CallTests.Facts(id: 5, wait: -5));

        Assert.Multiple(async () =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(await CallsAsync(), Is.Empty);
        });
    }

    [Test]
    public async Task Without_key_and_secret_a_step_does_nothing()
    {
        _harness.Settings.ApiConfigured = false;

        var result = await _harness.SyncAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(result.Value.Connected, Is.False);
            Assert.That(_harness.Binotel.Asked, Is.Empty);
            await using var db = _harness.NewContext();
            Assert.That(await db.CallSyncs.CountAsync(), Is.Zero);
        });
    }

    [Test]
    public async Task The_first_step_reads_the_recent_hours_then_history_backward_in_24_hour_windows()
    {
        var recentFrom = Now - CallSync.RecentOverlap;
        _harness.Binotel.Windows[recentFrom] = Read(CallTests.Facts(id: 1, start: Now.AddMinutes(-30)));
        _harness.Binotel.Windows[Now - CallSync.MaxWindow] = Read(CallTests.Facts(id: 2, start: Now.AddHours(-20)));

        var result = await _harness.SyncAsync(maxWindows: 3);

        Assert.Multiple(async () =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Windows, Is.EqualTo(3));
            Assert.That(result.Value.Added, Is.EqualTo(2));
            Assert.That(result.Value.CaughtUp, Is.True);
            Assert.That(result.Value.HistoryReachedAt, Is.EqualTo(Now - 2 * CallSync.MaxWindow));
            Assert.That(_harness.Binotel.Asked.All(x => x.To - x.From <= CallSync.MaxWindow), Is.True);
            Assert.That((await CallsAsync()).Select(x => x.BinotelCallId.Value), Is.EqualTo(new[] { 2L, 1L }));
        });
    }

    [Test]
    public async Task The_next_step_continues_where_the_last_stopped()
    {
        await _harness.SyncAsync(maxWindows: 2);
        _harness.Time.Advance(TimeSpan.FromHours(1));
        _harness.Binotel.Asked.Clear();

        await _harness.SyncAsync(maxWindows: 2);

        Assert.Multiple(() =>
        {
            Assert.That(_harness.Binotel.Asked[0].From, Is.EqualTo(Now - CallSync.RecentOverlap));
            Assert.That(_harness.Binotel.Asked[0].To, Is.EqualTo(Now.AddHours(1)));
            Assert.That(_harness.Binotel.Asked[1].To, Is.EqualTo(Now - CallSync.MaxWindow));
        });
    }

    [Test]
    public async Task A_call_read_twice_by_overlapping_windows_and_the_webhook_is_one_call()
    {
        await _harness.RecordAsync(CallTests.Facts(id: 1, start: Now.AddMinutes(-30)));
        _harness.Binotel.Windows[Now - CallSync.RecentOverlap] = Read(CallTests.Facts(id: 1, start: Now.AddMinutes(-30)),
            CallTests.Facts(id: 1, start: Now.AddMinutes(-30)));

        var result = await _harness.SyncAsync(maxWindows: 1);

        Assert.Multiple(async () =>
        {
            Assert.That(result.Value.Added, Is.Zero);
            Assert.That(await CallsAsync(), Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task A_failure_keeps_what_was_read_saves_the_reason_and_answers_unavailable()
    {
        _harness.Binotel.Windows[Now - CallSync.RecentOverlap] = Read(CallTests.Facts(id: 1, start: Now.AddMinutes(-30)));
        _harness.Binotel.FailFrom = "Binotel: невірний ключ або секрет API.";
        _harness.Binotel.FailAfter = 1;

        var result = await _harness.SyncAsync(maxWindows: 3);

        await using var db = _harness.NewContext();
        var sync = await db.CallSyncs.AsNoTracking().SingleAsync();
        Assert.Multiple(async () =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Unavailable));
            Assert.That(result.Errors, Does.Contain("Binotel: невірний ключ або секрет API."));
            Assert.That(_harness.Binotel.Asked, Has.Count.EqualTo(2));
            Assert.That(await CallsAsync(), Has.Count.EqualTo(1));
            Assert.That(sync.LastError, Is.EqualTo("Binotel: невірний ключ або секрет API."));
            Assert.That(sync.HistoryCursor, Is.EqualTo(Now), "the failed history window is read again");
        });
    }

    [Test]
    public async Task Skipped_calls_are_reported_and_count_as_calls_of_the_window()
    {
        _harness.Binotel.Windows[Now - CallSync.RecentOverlap] = new BinotelCallsRead([], ["#9: Невідомий тип дзвінка."], null);

        var result = await _harness.SyncAsync(maxWindows: 1);

        Assert.That(result.Value.Skipped, Is.EqualTo(new[] { "#9: Невідомий тип дзвінка." }));
    }
}
