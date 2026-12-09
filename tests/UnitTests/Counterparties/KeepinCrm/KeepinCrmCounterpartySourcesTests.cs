using System.Net;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Abstractions.Suppliers.KeepinCrm;
using Counterparties.Infrastructure.Integrations.KeepinCrm;
using Counterparties.Infrastructure.Integrations.KeepinCrm.Clients;
using Counterparties.Infrastructure.Integrations.KeepinCrm.Suppliers;
using Microsoft.Extensions.Options;
using UnitTests.Platform.KeepinCrm;

namespace UnitTests.Counterparties.KeepinCrm;

/// <summary>
/// The client and supplier readers on the shared KeepinCRM page client: their paging, and a failed page as the module's
/// «unavailable» exception with the shared Ukrainian reason. The HTTP rules are in <see cref="KeepinCrmPageClientTests"/>.
/// </summary>
public sealed class KeepinCrmCounterpartySourcesTests
{
    private static IOptions<KeepinCrmOptions> Settings(int pageSize = 2) =>
        Options.Create(new KeepinCrmOptions { PageSize = pageSize, MaxPages = 10, ClientMaxPages = 10 });

    [Test]
    public async Task Clients_are_read_until_total_pages_without_leads()
    {
        var keepin = new FakeKeepinCrm(request =>
        {
            var page = request.RequestUri!.Query.Contains("page=2") ? 2 : 1;
            return FakeKeepinCrm.Json(
                $$"""{ "items": [{ "id": {{page}}, "company": "Клієнт {{page}}" }], "pagination": { "total_pages": 2 } }""");
        });

        var clients = await new KeepinCrmClientHttpSource(keepin.Client(), Settings()).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(clients.Select(x => x.KeepinCrmId), Is.EqualTo(new[] { "1", "2" }));
            Assert.That(keepin.Requests.Select(x => x.RequestUri!.PathAndQuery), Is.EqualTo(new[]
            {
                "/v1/clients?page=1&q%5Blead_false%5D=true", "/v1/clients?page=2&q%5Blead_false%5D=true"
            }));
        });
    }

    [Test]
    public async Task Suppliers_stop_at_a_short_page()
    {
        var keepin = new FakeKeepinCrm(request => request.RequestUri!.Query.Contains("page=1")
            ? FakeKeepinCrm.Json("""[{ "id": 1, "title": "А" }, { "id": 2, "title": "Б" }]""")
            : FakeKeepinCrm.Json("""[{ "id": 3, "title": "В" }]"""));

        var suppliers = await new KeepinCrmSupplierClient(keepin.Client(), Settings()).GetAllAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(suppliers.Select(x => x.KeepinCrmId), Is.EqualTo(new[] { "1", "2", "3" }));
            Assert.That(keepin.Requests, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task A_failed_page_is_the_module_unavailable_exception_with_the_shared_reason()
    {
        var refused = new FakeKeepinCrm(_ => new HttpResponseMessage(HttpStatusCode.BadGateway));

        var clients = await Assert.ThrowsAsync<KeepinCrmClientsUnavailableException>(() =>
            new KeepinCrmClientHttpSource(refused.Client(), Settings()).GetAllAsync(CancellationToken.None));
        var suppliers = await Assert.ThrowsAsync<KeepinCrmUnavailableException>(() =>
            new KeepinCrmSupplierClient(new FakeKeepinCrm(_ => FakeKeepinCrm.Json("[]")).Client(key: null), Settings())
                .GetAllAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(clients!.Message, Is.EqualTo("KeepinCRM недоступний: HTTP 502. Дані в Brevi не змінено."));
            Assert.That(suppliers!.Message, Does.Contain("KeepinCrm__ApiKey"));
        });
    }
}
