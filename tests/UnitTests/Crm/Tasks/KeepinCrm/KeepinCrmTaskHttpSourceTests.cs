using System.Net;
using Crm.Infrastructure.Integrations.KeepinCrm.Tasks;
using Microsoft.Extensions.Options;

namespace UnitTests.Crm.Tasks.KeepinCrm;

/// <summary>Paging through GET /tasks and every failure as an «unavailable» result (TSK-002 R-01, R-06).</summary>
public sealed class KeepinCrmTaskHttpSourceTests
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

    private static KeepinCrmTaskHttpSource Source(FakeKeepinCrm handler, string? key = "secret-key", int maxPages = 10) =>
        new(new HttpClient(handler), Options.Create(new KeepinCrmTaskOptions
        {
            ApiKey = key, BaseUrl = "https://keepin.test/v1", TaskMaxPages = maxPages, TaskRequestsPerMinute = 0
        }), TimeProvider.System);

    [Test]
    public async Task Every_page_is_read_until_total_pages_with_the_key_header()
    {
        var handler = new FakeKeepinCrm(request =>
        {
            var page = request.RequestUri!.Query.Contains("page=2") ? 2 : 1;
            return Json($$"""{ "items": [{ "id": {{page}} }], "pagination": { "total_pages": 2 } }""");
        });

        var result = await Source(handler).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsAvailable, Is.True);
            Assert.That(result.Tasks.Select(x => x.Id), Is.EqualTo(new[] { 1L, 2L }));
            Assert.That(handler.Requests.Select(x => x.RequestUri!.ToString()), Is.EqualTo(new[]
            {
                "https://keepin.test/v1/tasks?page=1", "https://keepin.test/v1/tasks?page=2"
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
            Assert.That(result.Failure, Does.Contain("KeepinCrm__ApiKey").And.EndWith("Дані в Brevi не змінено."));
            Assert.That(handler.Requests, Is.Empty);
        });
    }

    [Test]
    public async Task An_error_status_is_unavailable_without_the_key_in_the_message()
    {
        var handler = new FakeKeepinCrm(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var result = await Source(handler).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Failure, Is.EqualTo("KeepinCRM недоступний: HTTP 500. Дані в Brevi не змінено."));
            Assert.That(result.Failure, Does.Not.Contain("secret-key"));
            Assert.That(result.Tasks, Is.Empty);
        });
    }

    [Test]
    public async Task A_network_failure_or_bad_JSON_is_unavailable()
    {
        var down = await Source(new FakeKeepinCrm(_ => throw new HttpRequestException("down")))
            .GetAllAsync(CancellationToken.None);
        var broken = await Source(new FakeKeepinCrm(_ => Json("{ not json"))).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(down.Failure, Is.EqualTo("KeepinCRM недоступний. Дані в Brevi не змінено."));
            Assert.That(broken.Failure, Is.EqualTo("KeepinCRM недоступний: некоректна відповідь JSON. Дані в Brevi не змінено."));
        });
    }

    [Test]
    public async Task Too_many_pages_stop_the_import_with_nothing_written()
    {
        var handler = new FakeKeepinCrm(_ => Json("""{ "items": [{ "id": 1 }], "pagination": { "total_pages": 99 } }"""));

        var result = await Source(handler, maxPages: 2).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Failure, Is.EqualTo("KeepinCRM має більше ніж 2 сторінок завдань. Дані в Brevi не змінено."));
            Assert.That(handler.Requests, Has.Count.EqualTo(2));
        });
    }
}
