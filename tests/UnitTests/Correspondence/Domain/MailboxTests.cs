using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Domain.Mailboxes;
using Correspondence.Domain.Mailboxes.Reading;

namespace UnitTests.Correspondence.Domain;

/// <summary>MAIL-001 R-10, R-12, R-13.</summary>
public sealed class MailboxTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
    private static readonly UserId Vadym = new(7);
    private static readonly UserId Nastia = new(8);
    private static readonly EmailAddress Address = EmailAddress.Create("Vadym@brevi.test").Value;

    [Test]
    public void The_first_window_is_the_last_week_of_history_and_the_floor_is_two_years()
    {
        var mailbox = New();

        Assert.That(mailbox.NextWindow(Now), Is.EqualTo(new ReadWindow(Now.AddDays(-7), Now, ReadWindowKind.History)));
        Assert.That(mailbox.HistoryFloor, Is.EqualTo(Now.AddYears(-2)));
    }

    [Test]
    public void New_letters_go_first_with_a_day_of_overlap()
    {
        var mailbox = New();
        var later = Now.AddMinutes(15);

        var window = mailbox.NextWindow(later)!.Value;
        mailbox.Complete(window);

        Assert.That(window, Is.EqualTo(new ReadWindow(Now.AddDays(-1), later, ReadWindowKind.Recent)));
        Assert.That(mailbox.RecentUntil, Is.EqualTo(later));
        Assert.That(mailbox.NextWindow(later)!.Value.Kind, Is.EqualTo(ReadWindowKind.History));
    }

    [Test]
    public void History_ends_exactly_at_the_floor()
    {
        var mailbox = New();
        var windows = 0;
        while (mailbox.NextWindow(Now) is { } window && windows++ < 200) mailbox.Complete(window);

        Assert.That(windows, Is.EqualTo(105));
        Assert.That(mailbox.HistoryCursor, Is.EqualTo(mailbox.HistoryFloor));
        Assert.That(mailbox.IsHistoryComplete, Is.True);
    }

    [Test]
    public void A_mailbox_of_somebody_else_is_refused_until_it_is_disconnected()
    {
        var mailbox = New();

        Assert.That(mailbox.Connect(Nastia, "Настя", "t2", Now).Error, Is.EqualTo(MailboxErrors.AddressTaken));
        Assert.That(mailbox.Disconnect(), Is.True);
        Assert.That(mailbox.Disconnect(), Is.False);
        Assert.That(mailbox.Connect(Nastia, "Настя", "t2", Now).IsSuccess, Is.True);
        Assert.That(mailbox.OwnerId, Is.EqualTo(Nastia));
    }

    [Test]
    public void A_withdrawn_consent_stops_reading_and_a_new_one_continues()
    {
        var mailbox = New();
        mailbox.Complete(mailbox.NextWindow(Now)!.Value);
        mailbox.Finish(Now, "Доступ відкликано", accessLost: true);
        Assert.That(mailbox.NextWindow(Now), Is.Null);

        var later = Now.AddDays(30);
        mailbox.Connect(Vadym, "Вадим", "t2", later);

        Assert.That((mailbox.NeedsReconnect, mailbox.LastError), Is.EqualTo((false, (string?)null)));
        Assert.That(mailbox.NextWindow(later)!.Value.From, Is.EqualTo(Now.AddDays(-1)));
        Assert.That((mailbox.HistoryCursor, mailbox.HistoryFloor), Is.EqualTo((Now.AddDays(-7), Now.AddYears(-2))));
    }

    [Test]
    public void A_token_and_an_owner_are_required()
    {
        Assert.That(Mailbox.Create(Vadym, "Вадим", Address, " ", Now).Error, Is.EqualTo(MailboxErrors.TokenRequired));
        Assert.That(Mailbox.Create(default, "Вадим", Address, "t", Now).Error, Is.EqualTo(MailboxErrors.OwnerRequired));
    }

    private static Mailbox New() => Mailbox.Create(Vadym, "Вадим", Address, "t1", Now).Value;
}
