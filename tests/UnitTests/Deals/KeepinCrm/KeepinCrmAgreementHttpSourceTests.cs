using System.Net;
using Deals.Infrastructure.Integrations.KeepinCrm;
using Microsoft.Extensions.Options;

namespace UnitTests.Deals.KeepinCrm;

/// <summary>Paging through GET /agreements and every failure as an «unavailable» result (DEAL-001 R-01, R-06).</summary>
public sealed class KeepinCrmAgreementHttpSourceTests
{
    private sealed class FakeKeepinCrm(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(answer(request));
        }
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };

    private static KeepinCrmAgreementHttpSource Source(FakeKeepinCrm handler, string? key = "secret-key", int maxPages = 10) =>
        new(new HttpClient(handler), Options.Create(new KeepinCrmDealOptions
        {
            ApiKey = key, BaseUrl = "https://keepin.test/v1", AgreementMaxPages = maxPages, AgreementRequestsPerMinute = 0
        }), TimeProvider.System);

    [Test]
    public async Task Every_page_is_read_until_total_pages_with_the_key_header()
    {
        var handler = new FakeKeepinCrm(request =>
        {
            var page = request.RequestUri!.Query.Contains("page=2") ? 2 : 1;
            return Json($$"""{ "agreements": [{ "id": {{page}} }], "pagination": { "total_pages": 2 } }""");
        });

        var result = await Source(handler).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsAvailable, Is.True);
            Assert.That(result.Agreements.Select(x => x.Id), Is.EqualTo(new[] { 1L, 2L }));
            Assert.That(handler.Requests.Select(x => x.RequestUri!.ToString()), Is.EqualTo(new[]
            {
                "https://keepin.test/v1/agreements?page=1", "https://keepin.test/v1/agreements?page=2"
            }));
            Assert.That(handler.Requests.All(x => x.Headers.GetValues("X-Auth-Token").Single() == "secret-key"));
        });
    }

    [Test]
    public async Task Without_a_key_nothing_is_called()
    {
        var handler = new FakeKeepinCrm(_ => Json("{}"));

        var result = await Source(handler, key: " ").GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Failure, Does.Contain("KeepinCrm__ApiKey").And.Contain("Дані в Brevi не змінено"));
            Assert.That(handler.Requests, Is.Empty);
        });
    }

    [Test]
    public async Task An_error_status_is_unavailable_and_never_shows_the_key()
    {
        var result = await Source(new FakeKeepinCrm(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)))
            .GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsAvailable, Is.False);
            Assert.That(result.Failure, Does.StartWith("KeepinCRM недоступний").And.Contain("401"));
            Assert.That(result.Failure, Does.Not.Contain("secret-key"));
            Assert.That(result.Agreements, Is.Empty);
        });
    }

    [Test]
    public async Task A_network_failure_or_bad_json_is_unavailable()
    {
        var down = await Source(new FakeKeepinCrm(_ => throw new HttpRequestException("boom")))
            .GetAllAsync(CancellationToken.None);
        var broken = await Source(new FakeKeepinCrm(_ => Json("{ not json"))).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(down.Failure, Does.StartWith("KeepinCRM недоступний"));
            Assert.That(broken.Failure, Does.StartWith("KeepinCRM недоступний"));
        });
    }

    [Test]
    public async Task More_pages_than_the_guard_is_unavailable()
    {
        var handler = new FakeKeepinCrm(_ => Json("""{ "agreements": [{ "id": 1 }], "pagination": { "total_pages": 99 } }"""));

        var result = await Source(handler, maxPages: 2).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Failure, Does.Contain("більше ніж 2 сторінок"));
            Assert.That(handler.Requests, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task Too_many_requests_waits_once_and_retries()
    {
        var calls = 0;
        var handler = new FakeKeepinCrm(_ =>
        {
            if (calls++ > 0) return Json("""{ "agreements": [{ "id": 1 }], "pagination": { "total_pages": 1 } }""");
            var limited = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            limited.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMilliseconds(1));
            return limited;
        });

        var result = await Source(handler).GetAllAsync(CancellationToken.None);

        Assert.That((result.IsAvailable, handler.Requests.Count), Is.EqualTo((true, 2)));
    }
}
