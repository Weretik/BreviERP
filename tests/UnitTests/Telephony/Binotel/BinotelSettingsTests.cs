using Microsoft.Extensions.Options;
using Telephony.Infrastructure.Integrations.Binotel;

namespace UnitTests.Telephony.Binotel;

/// <summary>What is set up for Binotel and the webhook checks (TEL-001 D7, D8).</summary>
public sealed class BinotelSettingsTests
{
    private static BinotelSettings Settings(BinotelOptions options) => new(Options.Create(options));

    [Test]
    public void Nothing_set_means_everything_is_off()
    {
        var settings = Settings(new BinotelOptions());

        Assert.Multiple(() =>
        {
            Assert.That(settings.ApiConfigured, Is.False);
            Assert.That(settings.WebhookConfigured, Is.False);
            Assert.That(settings.WebhookTokenMatches("anything"), Is.False);
            Assert.That(settings.WebhookTokenMatches(null), Is.False);
        });
    }

    [Test]
    public void Key_secret_and_token_turn_the_parts_on()
    {
        var settings = Settings(new BinotelOptions { Key = "k", Secret = "s", WebhookToken = " t-123 " });

        Assert.Multiple(() =>
        {
            Assert.That(settings.ApiConfigured, Is.True);
            Assert.That(settings.WebhookConfigured, Is.True);
            Assert.That(settings.WebhookTokenMatches("t-123"), Is.True);
            Assert.That(settings.WebhookTokenMatches("t-124"), Is.False);
        });
    }

    [Test]
    public void Company_and_addresses_are_checked_only_when_set()
    {
        var open = Settings(new BinotelOptions());
        var closed = Settings(new BinotelOptions { CompanyId = "55", AllowedIps = "194.88.218.116, 194.88.218.114" });

        Assert.Multiple(() =>
        {
            Assert.That(open.CompanyAllowed("1"), Is.True);
            Assert.That(open.AddressAllowed(null), Is.True);
            Assert.That(closed.CompanyAllowed("55"), Is.True);
            Assert.That(closed.CompanyAllowed("56"), Is.False);
            Assert.That(closed.AddressAllowed("194.88.218.114"), Is.True);
            Assert.That(closed.AddressAllowed("10.0.0.1"), Is.False);
            Assert.That(closed.AddressAllowed(null), Is.False);
        });
    }
}
