using Ardalis.Result;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Application.Features.Mailboxes.Commands.CompleteMailboxConnect;
using Correspondence.Application.Features.Mailboxes.Commands.StartMailboxConnect;
using UnitTests.Correspondence.Application.Support;
using static UnitTests.Correspondence.Application.Support.CorrespondenceTestHarness;

namespace UnitTests.Correspondence.Application;

/// <summary>«Підключити пошту» and «Відключити» (MAIL-001 R-10, R-11).</summary>
public sealed class MailboxConnectTests
{
    private CorrespondenceTestHarness _h = null!;

    [SetUp]
    public void SetUp() => _h = new CorrespondenceTestHarness();

    [TearDown]
    public void TearDown() => _h.Dispose();

    private Task<Result<StartMailboxConnectResponse>> StartAsync(int userId) =>
        new StartMailboxConnectHandler(_h.Consent, new FakeMailboxStaff(), _h.Protector)
            .Handle(new StartMailboxConnectCommand(userId), CancellationToken.None).AsTask();

    [Test]
    public async Task The_consent_page_carries_who_asked()
    {
        Assert.That((await StartAsync(Vadym)).Value.ConsentUrl, Does.Contain(Uri.EscapeDataString("7|Вадим")));
        Assert.That((await StartAsync(99)).Status, Is.EqualTo(ResultStatus.Conflict));
        _h.Consent.IsConfigured = false;
        Assert.That((await StartAsync(Vadym)).Errors, Is.EqualTo(new[] { StartMailboxConnectHandler.NotConfigured }));
    }

    [Test]
    public async Task A_mailbox_is_connected_with_the_address_google_confirmed()
    {
        Assert.That(await _h.ConnectAsync(address: "Vadym@Brevi.test"), Is.EqualTo("connected"));

        var mailbox = await _h.MyMailboxAsync(Vadym);
        Assert.That((mailbox.Address, mailbox.HistoryComplete), Is.EqualTo(("vadym@brevi.test", false)));
        await using var db = _h.NewContext();
        Assert.That(db.Mailboxes.Single().ProtectedRefreshToken, Is.EqualTo("[vadym]"), "never the bare token");
    }

    [Test]
    public async Task A_link_opened_by_somebody_else_connects_nothing()
    {
        Assert.That(await _h.ConnectAsync(Vadym, signedIn: Nastia), Is.EqualTo("error:expired"));
        Assert.That(await _h.ReturnAsync(new CompleteMailboxConnectCommand("code", "forged", null, Vadym)), Is.EqualTo("error:expired"));
        Assert.That((await _h.MyMailboxAsync(Vadym)).Address, Is.Null);
    }

    [Test]
    public async Task A_refusal_and_a_failure_of_google_are_named()
    {
        var state = _h.Protector.ProtectState(new ConsentState(Vadym, "Вадим"), TimeSpan.FromMinutes(1));
        Assert.That(await _h.ReturnAsync(new CompleteMailboxConnectCommand(null, state, "access_denied", Vadym)), Is.EqualTo("error:denied"));

        _h.Consent.Grant = GmailRead.Failed<GmailGrant>(GmailOutcome.AccessLost, "Не дозволено читання листів.");
        Assert.That(await _h.ReturnAsync(new CompleteMailboxConnectCommand("code", state, null, Vadym)), Is.EqualTo("error:google"));
    }

    [Test]
    public async Task One_person_has_one_mailbox_and_a_mailbox_one_owner()
    {
        await _h.ConnectAsync();
        Assert.That(await _h.ConnectAsync(Vadym, "second@brevi.test", "second"), Is.EqualTo("error:another"));
        Assert.That(await _h.ConnectAsync(Nastia), Is.EqualTo("error:taken"));

        await _h.DisconnectAsync(Vadym);
        Assert.That((await _h.DisconnectAsync(Vadym)).IsSuccess, Is.True, "a repeat changes nothing");
        Assert.That(await _h.ConnectAsync(Vadym, "second@brevi.test", "second"), Is.EqualTo("connected"));
    }
}
