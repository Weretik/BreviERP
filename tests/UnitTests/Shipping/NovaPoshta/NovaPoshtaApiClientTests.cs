using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Shipping.Application.Abstractions.NovaPoshta;
using Shipping.Domain.Shipments.Tracking;
using Shipping.Infrastructure.Integrations.NovaPoshta;

namespace UnitTests.Shipping.NovaPoshta;

/// <summary>Nova Poshta API 2.0 <c>getStatusDocuments</c> on a fake HTTP handler (SHP-001 R-06).</summary>
public sealed class NovaPoshtaApiClientTests
{
    private sealed class FakeHandler : HttpMessageHandler
    {
        public Queue<Func<HttpResponseMessage>> Answers { get; } = new();
        public List<JsonNode> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!);
            return Answers.Dequeue()();
        }
    }

    private FakeHandler _handler = null!;
    private NovaPoshtaOptions _options = null!;

    [SetUp]
    public void SetUp()
    {
        _handler = new FakeHandler();
        _options = new NovaPoshtaOptions { ApiKey = "np-key-1", BaseUrl = "https://np.test/v2.0/json/" };
    }

    [TearDown]
    public void TearDown() => _handler.Dispose();

    private NovaPoshtaApiClient Client() => new(new HttpClient(_handler), Options.Create(_options));

    private void Answer(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        _handler.Answers.Enqueue(() => new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

    [Test]
    public async Task Statuses_are_asked_with_numbers_and_phones_and_read()
    {
        Answer("""
            {"success":true,"data":[
              {"Number":"20450123456789","StatusCode":"9","Status":"Відправлення отримано",
               "ScheduledDeliveryDate":"20-12-2026 13:00:00","RecipientDateTime":"21.12.2026 10:15:00"},
              {"Number":"20450000000002","StatusCode":7,"Status":"Прибув у відділення",
               "ScheduledDeliveryDate":"2026-12-20 13:00:00","RecipientDateTime":""}],
             "errors":[],"warnings":[]}
            """);

        var read = await Client().GetStatusesAsync(
            [new WaybillQuery("20450123456789", "380671234567"), new WaybillQuery("20450000000002", null)],
            CancellationToken.None);

        Assert.That(read.IsAvailable, Is.True);
        var received = read.Statuses["20450123456789"];
        var atBranch = read.Statuses["20450000000002"];
        Assert.Multiple(() =>
        {
            Assert.That(received.State, Is.EqualTo(TrackingState.Received));
            Assert.That(received.ScheduledOn, Is.EqualTo(new DateOnly(2026, 12, 20)));
            Assert.That(received.ReceivedAt, Is.EqualTo(new DateTimeOffset(2026, 12, 21, 10, 15, 0, TimeSpan.FromHours(2))));
            Assert.That(atBranch.State, Is.EqualTo(TrackingState.AtBranch));
            Assert.That(atBranch.ReceivedAt, Is.Null);
        });
        var request = _handler.Requests.Single();
        Assert.Multiple(() =>
        {
            Assert.That(request["apiKey"]!.GetValue<string>(), Is.EqualTo("np-key-1"));
            Assert.That(request["modelName"]!.GetValue<string>(), Is.EqualTo("TrackingDocument"));
            Assert.That(request["calledMethod"]!.GetValue<string>(), Is.EqualTo("getStatusDocuments"));
            var documents = request["methodProperties"]!["Documents"]!.AsArray();
            Assert.That(documents[0]!["Phone"]!.GetValue<string>(), Is.EqualTo("380671234567"));
            Assert.That(documents[1]!["Phone"], Is.Null);
        });
    }

    [Test]
    public async Task Without_a_key_nothing_is_sent()
    {
        _options.ApiKey = " ";

        var read = await Client().GetStatusesAsync([new WaybillQuery("20450123456789", null)], CancellationToken.None);

        Assert.That(read.Failure, Is.EqualTo(NovaPoshtaApiClient.NotConfigured));
        Assert.That(_handler.Requests, Is.Empty);
    }

    [Test]
    public async Task An_error_answer_gives_its_reason_without_the_key()
    {
        Answer("""{"success":false,"data":[],"errors":["API key expired"]}""");

        var read = await Client().GetStatusesAsync([new WaybillQuery("20450123456789", null)], CancellationToken.None);

        Assert.That(read.Failure, Is.EqualTo("Нова пошта повернула помилку: API key expired."));
        Assert.That(read.Failure, Does.Not.Contain("np-key-1"));
    }

    [Test]
    public async Task Http_failures_and_broken_json_become_ukrainian_reasons()
    {
        Answer("{}", HttpStatusCode.BadGateway);
        Answer("not json");
        _handler.Answers.Enqueue(() => throw new HttpRequestException("down"));
        var waybills = new[] { new WaybillQuery("20450123456789", null) };

        Assert.That((await Client().GetStatusesAsync(waybills, CancellationToken.None)).Failure,
            Is.EqualTo("Нова пошта недоступна: HTTP 502."));
        Assert.That((await Client().GetStatusesAsync(waybills, CancellationToken.None)).Failure,
            Is.EqualTo("Нова пошта: некоректна відповідь JSON."));
        Assert.That((await Client().GetStatusesAsync(waybills, CancellationToken.None)).Failure,
            Is.EqualTo("Нова пошта недоступна."));
    }

    [Test]
    public void The_settings_say_only_whether_the_key_is_set()
    {
        Assert.That(new NovaPoshtaSettings(Options.Create(_options)).Configured, Is.True);
        Assert.That(new NovaPoshtaSettings(Options.Create(new NovaPoshtaOptions())).Configured, Is.False);
    }
}
