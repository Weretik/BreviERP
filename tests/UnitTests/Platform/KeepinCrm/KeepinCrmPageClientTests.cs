using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Time.Testing;

namespace UnitTests.Platform.KeepinCrm;

/// <summary>
/// The one KeepinCRM HTTP reader of every module: key header, pace, one retry on 429 and every failure as an «unavailable»
/// page with a Ukrainian reason that never shows the key.
/// </summary>
public sealed class KeepinCrmPageClientTests
{
    [Test]
    public async Task A_page_is_read_with_the_key_header_from_the_base_url()
    {
        var keepin = new FakeKeepinCrm(_ => FakeKeepinCrm.Json("""{ "tasks": [] }"""));

        var page = await keepin.Client().GetAsync("tasks?page=3", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(page.IsAvailable, Is.True);
            Assert.That(page.Payload!["tasks"], Is.Not.Null);
            Assert.That(keepin.Requests.Single().RequestUri!.ToString(), Is.EqualTo("https://keepin.test/v1/tasks?page=3"));
            Assert.That(keepin.Requests.Single().Headers.GetValues("X-Auth-Token").Single(), Is.EqualTo("secret-key"));
        });
    }

    [Test]
    public async Task Without_a_key_nothing_is_called()
    {
        var keepin = new FakeKeepinCrm(_ => FakeKeepinCrm.Json("{}"));

        var page = await keepin.Client(key: " ").GetAsync("clients?page=1", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(page.Failure, Does.Contain("KeepinCrm__ApiKey").And.EndWith("Дані в Brevi не змінено."));
            Assert.That(keepin.Requests, Is.Empty);
        });
    }

    [Test]
    public async Task An_error_status_a_network_failure_or_bad_json_is_unavailable_and_never_shows_the_key()
    {
        var refused = await new FakeKeepinCrm(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)).Client()
            .GetAsync("suppliers?page=1", CancellationToken.None);
        var down = await new FakeKeepinCrm(_ => throw new HttpRequestException("boom")).Client()
            .GetAsync("suppliers?page=1", CancellationToken.None);
        var broken = await new FakeKeepinCrm(_ => FakeKeepinCrm.Json("{ not json")).Client()
            .GetAsync("suppliers?page=1", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(refused.Failure, Does.StartWith("KeepinCRM недоступний").And.Contain("401"));
            Assert.That(down.Failure, Does.StartWith("KeepinCRM недоступний"));
            Assert.That(broken.Failure, Does.StartWith("KeepinCRM недоступний").And.Contain("JSON"));
            Assert.That(new[] { refused, down, broken }.Select(x => x.Failure),
                Has.All.EndWith("Дані в Brevi не змінено.").And.All.Not.Contain("secret-key"));
        });
    }

    [Test]
    public async Task Too_many_requests_waits_once_and_retries_then_gives_up()
    {
        var calls = 0;
        var once = new FakeKeepinCrm(_ => calls++ > 0 ? FakeKeepinCrm.Json("{}") : Limited());
        var always = new FakeKeepinCrm(_ => Limited());

        var retried = await once.Client().GetAsync("agreements?page=1", CancellationToken.None);
        var refused = await always.Client().GetAsync("agreements?page=1", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That((retried.IsAvailable, once.Requests.Count), Is.EqualTo((true, 2)));
            Assert.That((refused.Failure, always.Requests.Count), Is.EqualTo(("KeepinCRM недоступний: HTTP 429. Дані в Brevi не змінено.", 2)));
        });
    }

    [Test]
    public async Task Requests_of_one_run_are_paced_below_the_limit()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero));
        var keepin = new FakeKeepinCrm(_ => FakeKeepinCrm.Json("{}"));
        var client = keepin.Client(perMinute: 60, time: time);

        await client.GetAsync("tasks?page=1", CancellationToken.None);
        var second = client.GetAsync("tasks?page=2", CancellationToken.None);
        await Task.Yield();
        var waited = second.IsCompleted;
        time.Advance(TimeSpan.FromSeconds(1));
        await second;

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.False, "the second request waits a second at 60 a minute");
            Assert.That(keepin.Requests, Has.Count.EqualTo(2));
        });
    }

    private static HttpResponseMessage Limited()
    {
        var limited = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        limited.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromMilliseconds(1));
        return limited;
    }
}
