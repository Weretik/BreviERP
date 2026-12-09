using System.Net;
using Crm.Infrastructure.Integrations.KeepinCrm.Tasks;
using Microsoft.Extensions.Options;
using UnitTests.Platform.KeepinCrm;

namespace UnitTests.Crm.Tasks.KeepinCrm;

/// <summary>
/// Paging through GET /tasks on the shared page client and a failed page as an «unavailable» result (TSK-002 R-01, R-06).
/// The HTTP rules themselves are in <see cref="KeepinCrmPageClientTests"/>.
/// </summary>
public sealed class KeepinCrmTaskHttpSourceTests
{
    private static KeepinCrmTaskHttpSource Source(FakeKeepinCrm keepin, string? key = "secret-key", int maxPages = 10) =>
        new(keepin.Client(key), Options.Create(new KeepinCrmTaskOptions { TaskMaxPages = maxPages }));

    [Test]
    public async Task Every_page_is_read_until_total_pages_with_the_key_header()
    {
        var keepin = new FakeKeepinCrm(request =>
        {
            var page = request.RequestUri!.Query.Contains("page=2") ? 2 : 1;
            return FakeKeepinCrm.Json($$"""{ "items": [{ "id": {{page}} }], "pagination": { "total_pages": 2 } }""");
        });

        var result = await Source(keepin).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsAvailable, Is.True);
            Assert.That(result.Tasks.Select(x => x.Id), Is.EqualTo(new[] { 1L, 2L }));
            Assert.That(keepin.Requests.Select(x => x.RequestUri!.ToString()), Is.EqualTo(new[]
            {
                "https://keepin.test/v1/tasks?page=1", "https://keepin.test/v1/tasks?page=2"
            }));
            Assert.That(keepin.Requests.All(x => x.Headers.GetValues("X-Auth-Token").Single() == "secret-key"));
        });
    }

    [Test]
    public async Task A_failed_page_or_no_key_is_unavailable_with_nothing_read()
    {
        var refused = await Source(new FakeKeepinCrm(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)))
            .GetAllAsync(CancellationToken.None);
        var keepin = new FakeKeepinCrm(_ => FakeKeepinCrm.Json("{}"));
        var noKey = await Source(keepin, key: null).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(refused.Failure, Does.StartWith("KeepinCRM недоступний").And.Contain("401").And.Not.Contain("secret-key"));
            Assert.That(refused.Tasks, Is.Empty);
            Assert.That(noKey.Failure, Does.Contain("KeepinCrm__ApiKey"));
            Assert.That(keepin.Requests, Is.Empty);
        });
    }

    [Test]
    public async Task Too_many_pages_stop_the_import_with_nothing_written()
    {
        var keepin = new FakeKeepinCrm(_ =>
            FakeKeepinCrm.Json("""{ "items": [{ "id": 1 }], "pagination": { "total_pages": 99 } }"""));

        var result = await Source(keepin, maxPages: 2).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Failure, Is.EqualTo("KeepinCRM має більше ніж 2 сторінок завдань. Дані в Brevi не змінено."));
            Assert.That(keepin.Requests, Has.Count.EqualTo(2));
        });
    }
}
