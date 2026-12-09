using System.Net;
using Deals.Infrastructure.Integrations.KeepinCrm;
using Microsoft.Extensions.Options;
using UnitTests.Platform.KeepinCrm;

namespace UnitTests.Deals.KeepinCrm;

/// <summary>
/// Paging through GET /agreements on the shared page client and a failed page as an «unavailable» result (DEAL-001
/// R-01, R-06). The HTTP rules themselves are in <see cref="KeepinCrmPageClientTests"/>.
/// </summary>
public sealed class KeepinCrmAgreementHttpSourceTests
{
    private static KeepinCrmAgreementHttpSource Source(FakeKeepinCrm keepin, string? key = "secret-key", int maxPages = 10) =>
        new(keepin.Client(key), Options.Create(new KeepinCrmDealOptions { AgreementMaxPages = maxPages }));

    [Test]
    public async Task Every_page_is_read_until_total_pages_with_the_key_header()
    {
        var keepin = new FakeKeepinCrm(request =>
        {
            var page = request.RequestUri!.Query.Contains("page=2") ? 2 : 1;
            return FakeKeepinCrm.Json($$"""{ "agreements": [{ "id": {{page}} }], "pagination": { "total_pages": 2 } }""");
        });

        var result = await Source(keepin).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsAvailable, Is.True);
            Assert.That(result.Agreements.Select(x => x.Id), Is.EqualTo(new[] { 1L, 2L }));
            Assert.That(keepin.Requests.Select(x => x.RequestUri!.ToString()), Is.EqualTo(new[]
            {
                "https://keepin.test/v1/agreements?page=1", "https://keepin.test/v1/agreements?page=2"
            }));
            Assert.That(keepin.Requests.All(x => x.Headers.GetValues("X-Auth-Token").Single() == "secret-key"));
        });
    }

    [Test]
    public async Task A_failed_page_is_unavailable_with_nothing_read()
    {
        var keepin = new FakeKeepinCrm(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var result = await Source(keepin).GetAllAsync(CancellationToken.None);
        var noKey = await Source(new FakeKeepinCrm(_ => FakeKeepinCrm.Json("{}")), key: " ").GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsAvailable, Is.False);
            Assert.That(result.Failure, Does.StartWith("KeepinCRM недоступний").And.Contain("401"));
            Assert.That(result.Agreements, Is.Empty);
            Assert.That(noKey.Failure, Does.Contain("KeepinCrm__ApiKey"));
        });
    }

    [Test]
    public async Task More_pages_than_the_guard_is_unavailable()
    {
        var keepin = new FakeKeepinCrm(_ =>
            FakeKeepinCrm.Json("""{ "agreements": [{ "id": 1 }], "pagination": { "total_pages": 99 } }"""));

        var result = await Source(keepin, maxPages: 2).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Failure, Does.Contain("більше ніж 2 сторінок").And.EndWith("Дані в Brevi не змінено."));
            Assert.That(keepin.Requests, Has.Count.EqualTo(2));
        });
    }
}
