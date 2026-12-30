using System.Text;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Infrastructure.Integrations.Gmail.Consent;
using Microsoft.AspNetCore.DataProtection;

namespace UnitTests.Correspondence.Gmail;

/// <summary>Google's consent for reading only, and the protection of tokens (MAIL-001 R-11).</summary>
public sealed class GmailConsentTests
{
    private const string Scope = "openid email https://www.googleapis.com/auth/gmail.readonly";
    private FakeGoogleHandler _google = null!;
    private GmailConsent _consent = null!;

    [SetUp]
    public void SetUp()
    {
        _google = new FakeGoogleHandler();
        _consent = new GmailConsent(new HttpClient(_google), FakeGoogleHandler.Settings);
    }

    [TearDown]
    public void TearDown() => _google.Dispose();

    private static string IdToken(string payload) => $"h.{Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)).TrimEnd('=')}.s";

    [Test]
    public void The_consent_page_asks_only_to_read_and_for_a_lasting_token()
    {
        var query = Uri.UnescapeDataString(_consent.ConsentUrl("st-1").Query);
        Assert.Multiple(() =>
        {
            Assert.That(query, Does.Contain($"scope={Scope}").And.Contain("access_type=offline").And.Contain("state=st-1"));
            Assert.That(query, Does.Not.Contain("gmail.send").And.Not.Contain("gmail.modify"));
            Assert.That(_consent.ReturnUrl("error", "taken"), Does.EndWith("/crm/unsorted-letters?gmail=error&reason=taken"));
        });
    }

    [Test]
    public async Task The_address_comes_from_google()
    {
        _google.Answer($$"""{"access_token":"a","refresh_token":"r","scope":"{{Scope}}","id_token":"{{IdToken("""{"email":"v@brevi.test","email_verified":true}""")}}"}""");
        Assert.That((await _consent.ExchangeCodeAsync("code", CancellationToken.None)).Value, Is.EqualTo(new GmailGrant("v@brevi.test", "r")));
    }

    [TestCase("openid email", "r", true, "Не дозволено читання листів.")]
    [TestCase(Scope, null, true, "Google не видав постійний доступ.")]
    [TestCase(Scope, "r", false, "Google не повідомив адресу пошти.")]
    public async Task An_incomplete_consent_is_refused(string scope, string? refresh, bool verified, string reason)
    {
        var id = IdToken($$"""{"email":"v@brevi.test","email_verified":{{(verified ? "true" : "false")}}}""");
        _google.Answer($$"""{"access_token":"a","refresh_token":{{(refresh is null ? "null" : $"\"{refresh}\"")}},"scope":"{{scope}}","id_token":"{{id}}"}""");
        Assert.That((await _consent.ExchangeCodeAsync("code", CancellationToken.None)).Reason, Is.EqualTo(reason));
    }

    [Test]
    public void Tokens_are_encrypted_and_the_state_is_signed_and_expires()
    {
        var protector = new MailboxProtector(new EphemeralDataProtectionProvider());
        var token = protector.ProtectToken("refresh-1");
        var state = protector.ProtectState(new ConsentState(7, "Вадим"), TimeSpan.FromMinutes(1));
        Assert.Multiple(() =>
        {
            Assert.That(token, Does.Not.Contain("refresh-1"));
            Assert.That(protector.UnprotectToken(token), Is.EqualTo("refresh-1"));
            Assert.That(protector.UnprotectToken("garbage"), Is.Null);
            Assert.That(protector.UnprotectState(state), Is.EqualTo(new ConsentState(7, "Вадим")));
            Assert.That(protector.UnprotectState(state + "x"), Is.Null);
            Assert.That(protector.UnprotectState(protector.ProtectState(new ConsentState(7, "В"), TimeSpan.FromSeconds(-1))), Is.Null);
        });
    }
}
