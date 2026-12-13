using Telephony.Domain.Sync;

namespace UnitTests.Telephony.Domain;

/// <summary>The window plan and cursors of «Дзвінки Binotel» (TEL-001 D4, R-04).</summary>
public sealed class CallSyncTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public void The_first_plan_reads_the_last_two_hours_then_the_history_backward_in_24_hour_windows()
    {
        var sync = CallSync.Start(Now);

        var plan = sync.Plan(Now, 4);

        Assert.Multiple(() =>
        {
            Assert.That(plan[0], Is.EqualTo(new CallWindow(Now.AddHours(-2), Now, CallWindowKind.Recent)));
            Assert.That(plan.Skip(1).Select(x => x.Kind), Is.All.EqualTo(CallWindowKind.History));
            Assert.That(plan[1].To, Is.EqualTo(Now));
            Assert.That(plan.Skip(1).Select(x => x.To - x.From), Is.All.EqualTo(CallSync.MaxWindow));
            Assert.That(plan[2].To, Is.EqualTo(plan[1].From), "history windows touch");
            Assert.That(plan.All(x => x.To - x.From < TimeSpan.FromHours(24)), Is.True, "Binotel's 24-hour limit");
        });
    }

    [Test]
    public void A_long_pause_is_caught_up_window_by_window()
    {
        var sync = CallSync.Start(Now);
        var later = Now.AddDays(3);

        var recent = sync.Plan(later, 10).Where(x => x.Kind == CallWindowKind.Recent).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(recent.First().From, Is.EqualTo(Now - CallSync.RecentOverlap));
            Assert.That(recent.Last().To, Is.EqualTo(later));
            Assert.That(recent.Zip(recent.Skip(1)).All(x => x.First.To == x.Second.From), Is.True);
        });
    }

    [Test]
    public void Cursors_move_only_over_windows_read()
    {
        var sync = CallSync.Start(Now);
        var plan = sync.Plan(Now.AddMinutes(30), 3);

        sync.Complete(plan[0], 2, Now);
        sync.Complete(plan[1], 0, Now);

        Assert.Multiple(() =>
        {
            Assert.That(sync.RecentUntil, Is.EqualTo(Now.AddMinutes(30)));
            Assert.That(sync.HistoryCursor, Is.EqualTo(plan[1].From));
            Assert.That(sync.EmptyDaysInRow, Is.EqualTo(1));
            Assert.That(sync.IsHistoryComplete, Is.False);
        });
    }

    [Test]
    public void A_window_with_calls_resets_the_empty_count()
    {
        var sync = CallSync.Start(Now);
        var plan = sync.Plan(Now, 3);

        sync.Complete(plan[1], 0, Now);
        sync.Complete(plan[2], 4, Now);

        Assert.That(sync.EmptyDaysInRow, Is.Zero);
    }

    [Test]
    public void History_completes_after_180_empty_windows_and_is_not_planned_again()
    {
        var sync = CallSync.Start(Now);
        while (!sync.IsHistoryComplete)
            foreach (var window in sync.Plan(Now, 50).Where(x => x.Kind == CallWindowKind.History))
                sync.Complete(window, 0, Now);

        Assert.Multiple(() =>
        {
            Assert.That(sync.EmptyDaysInRow, Is.EqualTo(CallSync.EmptyDaysToStop));
            Assert.That(sync.HistoryCompletedAt, Is.EqualTo(Now));
            Assert.That(sync.Plan(Now, 50).Select(x => x.Kind), Is.All.EqualTo(CallWindowKind.Recent));
        });
    }

    [Test]
    public void History_stops_at_the_floor_date()
    {
        var sync = CallSync.Start(CallSync.HistoryFloor.AddHours(30));
        foreach (var window in sync.Plan(CallSync.HistoryFloor.AddHours(30), 10).Where(x => x.Kind == CallWindowKind.History))
            sync.Complete(window, 5, Now);

        Assert.Multiple(() =>
        {
            Assert.That(sync.HistoryCursor, Is.EqualTo(CallSync.HistoryFloor));
            Assert.That(sync.IsHistoryComplete, Is.True);
        });
    }

    [Test]
    public void Finish_keeps_the_last_error_short_and_clears_it_on_success()
    {
        var sync = CallSync.Start(Now);

        sync.Finish(Now, new string('х', 700));
        var failed = sync.LastError;
        sync.Finish(Now.AddHours(1), null);

        Assert.Multiple(() =>
        {
            Assert.That(failed!.Length, Is.EqualTo(CallSync.LastErrorMaxLength));
            Assert.That((sync.LastError, sync.LastRunAt, sync.Version), Is.EqualTo(((string?)null, (DateTimeOffset?)Now.AddHours(1), 2)));
        });
    }
}
