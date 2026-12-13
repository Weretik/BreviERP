using Telephony.Api.DependencyInjection;
using UnitTests.TestSupport;

namespace UnitTests.Telephony.Api;

/// <summary>«Дзвінки» need the calls page, «Телефонія Binotel» its own; the webhook is open but token-checked (TEL-001).</summary>
public sealed class TelephonyContractTests
{
    [TestCase("getCustomerCalls", "GET", "access:calls", null)]
    [TestCase("getCallRecording", "GET", "access:calls", null)]
    [TestCase("getTelephonyStatus", "GET", "access:telephony-settings", null)]
    [TestCase("getInternalLines", "GET", "access:telephony-settings", null)]
    [TestCase("getTelephonyStaff", "GET", "access:telephony-settings", null)]
    [TestCase("createInternalLine", "POST", "access:telephony-settings", "edit")]
    [TestCase("updateInternalLine", "PUT", "access:telephony-settings", "edit")]
    [TestCase("deleteInternalLine", "DELETE", "access:telephony-settings", "edit")]
    public void Operation_needs_its_page(string operation, string method, string policy, string? action)
    {
        var endpoint = MappedEndpoints.Named(app => app.MapTelephonyEndpoints(), operation);
        Assert.Multiple(() =>
        {
            Assert.That(endpoint.Method, Is.EqualTo(method));
            Assert.That(endpoint.Policies, Is.EqualTo(new[] { policy }));
            Assert.That(endpoint.Action, Is.EqualTo(action));
            Assert.That(endpoint.Tag, Is.EqualTo("Telephony"));
            Assert.That(endpoint.Anonymous, Is.False);
            Assert.That(ApiContract.OperationIds, Does.Contain(operation));
        });
    }

    [Test]
    public void The_webhook_is_anonymous_and_kept_out_of_the_contract()
    {
        var endpoint = MappedEndpoints.Named(app => app.MapTelephonyEndpoints(), "receiveBinotelWebhook");
        Assert.Multiple(() =>
        {
            Assert.That(endpoint.Method, Is.EqualTo("POST"));
            Assert.That(endpoint.Route, Is.EqualTo("api/telephony/binotel/webhook/{token}"));
            Assert.That(endpoint.Anonymous, Is.True);
            Assert.That(ApiContract.OperationIds, Does.Not.Contain("receiveBinotelWebhook"));
        });
    }
}
