using Ardalis.Result;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Domain.Letters.ValueObjects;
using UnitTests.Correspondence.Application.Support;
using static UnitTests.Correspondence.Application.Support.CorrespondenceTestHarness;
using static UnitTests.Correspondence.Domain.LetterFactsBuilder;

namespace UnitTests.Correspondence.Application;

/// <summary>The task «Листування Gmail» and files of letters (MAIL-001 R-12–R-15).</summary>
public sealed class MailboxReadingTests
{
    private CorrespondenceTestHarness _h = null!;

    [SetUp]
    public void SetUp() => _h = new CorrespondenceTestHarness();

    [TearDown]
    public void TearDown() => _h.Dispose();

    [Test]
    public async Task SC02_the_history_is_read_for_two_years_and_a_second_run_adds_nothing()
    {
        await _h.ConnectAsync();
        _h.Gmail.Put("vadym", Received("new", "a@x.ua", at: Now.AddHours(-1)), Received("old", "a@x.ua", at: Now.AddMonths(-23)),
            Received("older", "a@x.ua", at: Now.AddMonths(-25)));

        Assert.That(await _h.SyncAsync(), Is.EqualTo(2), "older than two years is not read");
        Assert.That((await _h.MyMailboxAsync(Vadym)).HistoryComplete, Is.True);

        _h.Time.Advance(TimeSpan.FromMinutes(15));
        _h.Gmail.Put("vadym", Received("next", "a@x.ua", at: Now.AddMinutes(10)));
        Assert.That(await _h.SyncAsync(), Is.EqualTo(1));
        Assert.That(_h.Gmail.Read, Has.Count.EqualTo(3), "known letters are not read from Gmail again");
        Assert.That((await _h.UnsortedAsync()).Total, Is.EqualTo(3));
    }

    [Test]
    public async Task A_window_with_many_letters_takes_several_steps()
    {
        await _h.ConnectAsync();
        _h.Gmail.Put("vadym", Enumerable.Range(1, 5).Select(x => Received($"g{x}", "a@x.ua", at: Now.AddHours(-x))).ToArray());

        var first = (await _h.StepAsync(2)).Value;
        var second = (await _h.StepAsync(2)).Value;
        var third = (await _h.StepAsync(2)).Value;

        Assert.That((first.Added, second.Added, third.Added), Is.EqualTo((2, 2, 1)));
    }

    [Test]
    public async Task SC12_a_failure_in_the_middle_keeps_what_was_read_and_the_next_run_continues()
    {
        await _h.ConnectAsync();
        _h.Gmail.Put("vadym", Received("g1", "a@x.ua", at: Now.AddHours(-1)), Received("g2", "a@x.ua", at: Now.AddHours(-2)));
        _h.Gmail.FailAfterLetters = 1;

        var step = (await _h.StepAsync()).Value;
        Assert.That((step.Added, step.Finished, step.Failure, step.AccessLost), Is.EqualTo((1, true, "Gmail не відповів.", false)));
        Assert.That((await _h.MyMailboxAsync(Vadym)).LastError, Is.EqualTo("Gmail не відповів."));

        _h.Gmail.FailAfterLetters = int.MaxValue;
        Assert.That(await _h.SyncAsync(), Is.EqualTo(1));
        Assert.That((await _h.MyMailboxAsync(Vadym)).LastError, Is.Null);
    }

    [Test]
    public async Task SC11_a_withdrawn_consent_asks_to_connect_again_and_the_other_mailbox_is_read()
    {
        await _h.ConnectAsync();
        await _h.ConnectAsync(Nastia, "nastia@brevi.test", "nastia");
        _h.Gmail.Withdrawn.Add("vadym");
        _h.Gmail.Put("nastia", Received("n1", "a@x.ua", "nastia@brevi.test"));

        Assert.That(await _h.SyncAsync(), Is.EqualTo(1));
        Assert.That((await _h.MyMailboxAsync(Vadym)).NeedsReconnect, Is.True);
        Assert.That((await _h.MyMailboxAsync(Nastia)).NeedsReconnect, Is.False);

        _h.Gmail.Withdrawn.Clear();
        Assert.That(await _h.ConnectAsync(), Is.EqualTo("connected"));
        Assert.That((await _h.MyMailboxAsync(Vadym)).NeedsReconnect, Is.False);
    }

    [Test]
    public async Task SC13_without_the_google_client_nothing_runs()
    {
        _h.Consent.IsConfigured = false;

        Assert.That((await _h.StepAsync()).Value.Configured, Is.False);
        Assert.That((await _h.MyMailboxAsync(Vadym)).Configured, Is.False);
    }

    [Test]
    public async Task An_unreadable_letter_does_not_stop_the_rest()
    {
        await _h.ConnectAsync();
        _h.Gmail.Put("vadym", Received("bad", "a@x.ua", at: Now.AddHours(-1)), Received("good", "a@x.ua", at: Now.AddHours(-2)));
        _h.Gmail.Unreadable.Add("bad");

        var step = (await _h.StepAsync()).Value;

        Assert.That((step.Added, step.Skipped, step.Failure), Is.EqualTo((1, 1, (string?)null)));
    }

    [Test]
    public async Task A_file_is_read_from_gmail_and_says_why_it_cannot_be()
    {
        await _h.ConnectAsync();
        var client = _h.Customers.Add("Альфа", "a@x.ua");
        var card = new CardTarget(client.PublicId, null);
        _h.Gmail.Put("vadym", Received("g1", "a@x.ua") with
        {
            Attachments = [new AttachmentFacts("1", "Рахунок.pdf", "application/pdf", 3, false)]
        });
        _h.Gmail.Files["g1/1"] = new GmailFile("Рахунок.pdf", [1, 2, 3]);
        await _h.SyncAsync();
        var row = (await _h.CustomerLettersAsync(client)).Value.Items.Single();
        Assert.That(row.HasFiles, Is.True);

        var file = (await _h.FileAsync(row.Id, "1", card)).Value;
        Assert.That((file.FileName, file.Content.Length), Is.EqualTo(("Рахунок.pdf", 3)));
        Assert.That((await _h.FileAsync(row.Id, "9", card)).Status, Is.EqualTo(ResultStatus.NotFound));

        _h.Gmail.Files.Clear();
        Assert.That((await _h.FileAsync(row.Id, "1", card)).Errors, Is.EqualTo(new[] { LetterMessages.FileGone }));

        await _h.DisconnectAsync(Vadym);
        var off = await _h.FileAsync(row.Id, "1", card);
        Assert.That((off.Status, off.Errors.Single()), Is.EqualTo((ResultStatus.Unavailable, LetterMessages.MailboxOff)));
        Assert.That((await _h.CustomerLettersAsync(client)).Value.Total, Is.EqualTo(1), "the letters stay");
    }
}
