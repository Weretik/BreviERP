using Telephony.Domain.Calls;
using Telephony.Domain.Calls.Enums;
using Telephony.Domain.Calls.ValueObjects;

namespace UnitTests.Telephony.Domain;

/// <summary>A Binotel call and its rules (TEL-001 R-01, R-02).</summary>
public sealed class CallTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    public static CallFacts Facts(long id = 101, CallDirection direction = CallDirection.Incoming,
        string? disposition = "ANSWER", string? external = "0504698675", string? internalNumber = "901",
        string? employee = "Олена", int wait = 5, int talk = 125, DateTimeOffset? start = null) =>
        new(id, start ?? Now.AddHours(-1), direction, disposition, external, internalNumber, employee, wait, talk);

    [Test]
    public void A_call_keeps_the_facts_and_the_match_key_of_the_outside_number()
    {
        var call = Call.Record(Facts(external: "+38 (050) 469-86-75"), Now).Value;

        Assert.Multiple(() =>
        {
            Assert.That(call.BinotelCallId, Is.EqualTo(new BinotelCallId(101)));
            Assert.That(call.ExternalNumber, Is.EqualTo("+38 (050) 469-86-75"));
            Assert.That(call.ExternalKey, Is.EqualTo("504698675"));
            Assert.That(call.Outcome, Is.EqualTo(CallOutcome.Answered));
            Assert.That((call.InternalNumber, call.EmployeeName), Is.EqualTo(("901", "Олена")));
            Assert.That((call.WaitSeconds, call.TalkSeconds), Is.EqualTo((5, 125)));
            Assert.That((call.CreatedAt, call.UpdatedAt, call.Version), Is.EqualTo((Now, Now, 0)));
            Assert.That(call.HasRecording, Is.True);
            Assert.That(call.IsMissed, Is.False);
        });
    }

    [TestCase("ANSWER", CallOutcome.Answered)]
    [TestCase("transfer", CallOutcome.Answered)]
    [TestCase("NOANSWER", CallOutcome.NoAnswer)]
    [TestCase("CANCEL", CallOutcome.NoAnswer)]
    [TestCase("BUSY", CallOutcome.Busy)]
    [TestCase("CONGESTION", CallOutcome.Failed)]
    [TestCase("CHANUNAVAIL", CallOutcome.Failed)]
    [TestCase("FAILED", CallOutcome.Failed)]
    [TestCase("VM", CallOutcome.Voicemail)]
    [TestCase("VM-SUCCESS", CallOutcome.Voicemail)]
    [TestCase("SMS-SUCCESS", CallOutcome.Other)]
    [TestCase("", CallOutcome.Other)]
    public void The_disposition_gives_the_outcome(string disposition, CallOutcome outcome) =>
        Assert.That(Call.Record(Facts(disposition: disposition), Now).Value.Outcome, Is.EqualTo(outcome));

    [Test]
    public void An_incoming_call_nobody_answered_is_missed_and_has_no_recording()
    {
        var call = Call.Record(Facts(disposition: "NOANSWER", talk: 0), Now).Value;
        var outgoing = Call.Record(Facts(direction: CallDirection.Outgoing, disposition: "NOANSWER", talk: 0), Now).Value;

        Assert.Multiple(() =>
        {
            Assert.That((call.IsMissed, call.HasRecording), Is.EqualTo((true, false)));
            Assert.That(outgoing.IsMissed, Is.False, "an outgoing call is never missed");
            Assert.That(Call.Record(Facts(talk: 0), Now).Value.HasRecording, Is.False, "answered but zero seconds");
        });
    }

    [Test]
    public void Refresh_with_the_same_facts_changes_nothing()
    {
        var call = Call.Record(Facts(), Now).Value;

        var refreshed = call.Refresh(Facts(), Now.AddHours(1));

        Assert.That((refreshed.Value, call.UpdatedAt, call.Version), Is.EqualTo((false, Now, 0)));
    }

    [Test]
    public void Refresh_with_newer_facts_takes_them()
    {
        var call = Call.Record(Facts(disposition: "NOANSWER", talk: 0), Now).Value;

        var refreshed = call.Refresh(Facts(disposition: "ANSWER", talk: 30, employee: "Ірина"), Now.AddHours(1));

        Assert.Multiple(() =>
        {
            Assert.That(refreshed.Value, Is.True);
            Assert.That((call.Outcome, call.TalkSeconds, call.EmployeeName), Is.EqualTo((CallOutcome.Answered, 30, "Ірина")));
            Assert.That((call.UpdatedAt, call.Version), Is.EqualTo((Now.AddHours(1), 1)));
        });
    }

    [Test]
    public void Refresh_refuses_facts_of_another_call() =>
        Assert.That(Call.Record(Facts(), Now).Value.Refresh(Facts(id: 102), Now).Error,
            Is.EqualTo(CallErrors.BinotelIdInvalid));

    [Test]
    public void Broken_facts_are_refused()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Call.Record(Facts(id: 0), Now).Error, Is.EqualTo(CallErrors.BinotelIdInvalid));
            Assert.That(Call.Record(Facts(start: default(DateTimeOffset)), Now).Error, Is.EqualTo(CallErrors.StartRequired));
            Assert.That(Call.Record(Facts(direction: (CallDirection)7), Now).Error, Is.EqualTo(CallErrors.DirectionInvalid));
            Assert.That(Call.Record(Facts(external: "12"), Now).Error, Is.EqualTo(CallErrors.ExternalNumberInvalid));
            Assert.That(Call.Record(Facts(external: null), Now).Error, Is.EqualTo(CallErrors.ExternalNumberInvalid));
            Assert.That(Call.Record(Facts(external: new string('1', 31)), Now).Error, Is.EqualTo(CallErrors.ExternalNumberTooLong));
            Assert.That(Call.Record(Facts(internalNumber: new string('1', 21)), Now).Error, Is.EqualTo(CallErrors.InternalNumberTooLong));
            Assert.That(Call.Record(Facts(talk: -1), Now).Error, Is.EqualTo(CallErrors.SecondsNegative));
        });
    }

    [Test]
    public void Long_texts_from_Binotel_are_cut_so_no_call_is_lost()
    {
        var call = Call.Record(Facts(employee: new string('я', 300), disposition: new string('A', 40)), Now).Value;

        Assert.That((call.EmployeeName!.Length, call.Disposition.Length), Is.EqualTo((200, 30)));
    }

    [TestCase("0504698675", "504698675")]
    [TestCase("380504698675", "504698675")]
    [TestCase("+380 50 469 86 75", "504698675")]
    [TestCase("2345", "2345")]
    [TestCase(null, "")]
    public void The_match_key_is_the_last_nine_digits(string? phone, string key) =>
        Assert.That(ExternalPhone.KeyOf(phone), Is.EqualTo(key));
}
