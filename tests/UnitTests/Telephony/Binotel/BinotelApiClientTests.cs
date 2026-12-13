using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Telephony.Domain.Calls.ValueObjects;
using Telephony.Infrastructure.Integrations.Binotel;

namespace UnitTests.Telephony.Binotel;

/// <summary>Binotel REST API 4.0 on a fake HTTP handler (TEL-001 R-05).</summary>
public sealed class BinotelApiClientTests
{
    private sealed class FakeHandler : HttpMessageHandler
    {
        public Queue<HttpResponseMessage> Answers { get; } = new();
        public List<(Uri Url, JsonNode Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!, JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!));
            return Answers.Dequeue();
        }
    }

    private FakeHandler _handler = null!;
    private BinotelOptions _options = null!;

    [SetUp]
    public void SetUp()
    {
        _handler = new FakeHandler();
        _options = new BinotelOptions { Key = "k-1", Secret = "s-1", RequestsPerMinute = 0, TooFrequentWaitSeconds = 0 };
    }

    [TearDown]
    public void TearDown() => _handler.Dispose();

    private BinotelApiClient Client()
    {
        var time = new FakeTimeProvider();
        return new BinotelApiClient(new HttpClient(_handler), Options.Create(_options), new BinotelRequestPace(time), time);
    }

    private void Answer(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        _handler.Answers.Enqueue(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

    [Test]
    public async Task The_call_list_sends_key_secret_and_the_window_and_reads_calls_keyed_by_id()
    {
        Answer("""
            {"status":"success","callDetails":{
              "11":{"generalCallID":"11","startTime":"1765620000","callType":"0","externalNumber":"0504698675","billsec":"5","disposition":"ANSWER"},
              "12":{"generalCallID":"12","startTime":"1765620100","callType":"7"}}}
            """);
        var from = DateTimeOffset.FromUnixTimeSeconds(1765600000);

        var read = await Client().ListCallsAsync(from, from.AddHours(23), CancellationToken.None);

        var (url, body) = _handler.Requests.Single();
        Assert.Multiple(() =>
        {
            Assert.That(url.ToString(), Is.EqualTo("https://api.binotel.com/api/4.0/stats/list-of-calls-for-period.json"));
            Assert.That(body["key"]!.GetValue<string>(), Is.EqualTo("k-1"));
            Assert.That(body["secret"]!.GetValue<string>(), Is.EqualTo("s-1"));
            Assert.That(body["startTime"]!.GetValue<long>(), Is.EqualTo(1765600000L));
            Assert.That(body["stopTime"]!.GetValue<long>(), Is.EqualTo(1765600000L + 23 * 3600));
            Assert.That(read.IsAvailable, Is.True);
            Assert.That(read.Calls.Single().BinotelCallId, Is.EqualTo(11L));
            Assert.That(read.Skipped.Single(), Does.StartWith("#12"));
        });
    }

    [Test]
    public async Task An_empty_list_comes_as_an_array()
    {
        Answer("""{"status":"success","callDetails":[]}""");

        var read = await Client().ListCallsAsync(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddHours(1),
            CancellationToken.None);

        Assert.That(read.Calls, Is.Empty);
    }

    [Test]
    public async Task Too_frequent_waits_once_and_retries()
    {
        Answer("""{"status":"error","code":106,"message":"Too frequent"}""");
        Answer("""{"status":"success","callDetails":[]}""");

        var read = await Client().ListCallsAsync(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddHours(1),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(read.IsAvailable, Is.True);
            Assert.That(_handler.Requests, Has.Count.EqualTo(2));
        });
    }

    [TestCase("""{"status":"error","code":121,"message":"wrong"}""", HttpStatusCode.OK, "невірний ключ або секрет")]
    [TestCase("""{"status":"error","code":120}""", HttpStatusCode.OK, "компанію вимкнено")]
    [TestCase("""{"status":"error","code":999,"message":"Boom"}""", HttpStatusCode.OK, "помилку 999: Boom")]
    [TestCase("oops", HttpStatusCode.OK, "некоректна відповідь")]
    [TestCase("{}", HttpStatusCode.BadGateway, "HTTP 502")]
    [TestCase("""{"status":"success","callDetails":"x"}""", HttpStatusCode.OK, "незрозуміла відповідь")]
    public async Task A_failure_has_a_ukrainian_reason_without_the_secret(string json, HttpStatusCode status, string reason)
    {
        Answer(json, status);

        var read = await Client().ListCallsAsync(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddHours(1),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(read.Failure, Does.Contain(reason));
            Assert.That(read.Failure, Does.Not.Contain("s-1"));
        });
    }

    [Test]
    public async Task Without_key_and_secret_nothing_is_sent()
    {
        _options.Secret = " ";

        var read = await Client().GetRecordingAsync(new BinotelCallId(5), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(read.Failure, Is.EqualTo(BinotelApiClient.NotConfigured));
            Assert.That(_handler.Requests, Is.Empty);
        });
    }

    [TestCase("https://records.binotel.com/a.mp3", "https://records.binotel.com/a.mp3")]
    [TestCase("http://records.binotel.com/a.mp3", null)]
    [TestCase("", null)]
    public async Task The_recording_link_is_only_an_https_address(string link, string? expected)
    {
        Answer($$"""{"status":"success","url":"{{link}}"}""");

        var read = await Client().GetRecordingAsync(new BinotelCallId(5), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(read.Url, Is.EqualTo(expected));
            Assert.That(_handler.Requests.Single().Body["generalCallID"]!.GetValue<string>(), Is.EqualTo("5"));
        });
    }
}
