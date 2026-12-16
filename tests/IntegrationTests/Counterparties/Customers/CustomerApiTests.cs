using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ardalis.Result;
using Counterparties.Api.DependencyInjection;
using IntegrationTests.Crm.Support;
using Mediator;
using Moq;
using Counterparties.Application.Features.Customers.Commands.CreateCustomer;
using Counterparties.Application.Features.Customers.Queries.GetCustomers;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;

namespace IntegrationTests.Counterparties.Customers;

[NonParallelizable]
public sealed class CustomerApiTests
{
    private static Task<CrmApiTestHost> Host() => CrmApiTestHost.CreateAsync(map: app => app.MapCounterpartiesEndpoints());

    [TestCase("/api/counterparties/customers", HttpStatusCode.OK)]
    [TestCase("/api/crm/customers", HttpStatusCode.NotFound)]
    public async Task New_path_answers_and_the_release_1_alias_is_gone(string path, HttpStatusCode expected)
    {
        await using var host = await Host();
        host.Sender.Setup(x => x.Send(It.IsAny<GetCustomersQuery>(), It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<PagedResult<IReadOnlyList<CustomerSummary>>>(new PagedResult<IReadOnlyList<CustomerSummary>>(new PagedInfo(1, 25, 0, 0), [])));
        using var actor = CrmApiTestHost.AsRole(host.Client, "Manager", "22");

        Assert.That((await host.Client.GetAsync(path)).StatusCode, Is.EqualTo(expected));
    }

    [Test]
    public async Task AnonymousAndUserCannotReadAndManagerCannotMerge()
    {
        await using var host = await Host();
        Assert.That((await host.Client.GetAsync("/api/counterparties/customers")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        using (CrmApiTestHost.AsRole(host.Client, "User", "22"))
            Assert.That((await host.Client.GetAsync("/api/counterparties/customers")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using (CrmApiTestHost.AsRole(host.Client, "Manager", "22"))
            Assert.That((await host.Client.PostAsJsonAsync($"/api/counterparties/customers/{Guid.NewGuid()}/merge", new { })).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task ListPreservesValueAndPagedInfoAndRejectsInvalidPageBeforeSender()
    {
        await using var host = await Host();
        host.Sender.Setup(x => x.Send(It.IsAny<GetCustomersQuery>(), It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<PagedResult<IReadOnlyList<CustomerSummary>>>(new PagedResult<IReadOnlyList<CustomerSummary>>(new PagedInfo(2, 25, 3, 51), [])));
        using var actor = CrmApiTestHost.AsRole(host.Client, "Manager", "22");
        var response = await host.Client.GetAsync("/api/counterparties/customers?page=2");
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(json.GetProperty("value").GetArrayLength(), Is.Zero);
        Assert.That(json.GetProperty("pagedInfo").GetProperty("totalRecords").GetInt64(), Is.EqualTo(51));
        Assert.That((await host.Client.GetAsync("/api/counterparties/customers?page=0")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        host.Sender.Verify(x => x.Send(It.Is<GetCustomersQuery>(q => q.Actor.UserId == 22 && q.Page == 2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreationUsesAuthenticatedActorAndReturnsCreatedLocation()
    {
        await using var host = await Host();
        var id = Guid.NewGuid();
        host.Sender.Setup(x => x.Send(It.IsAny<CreateCustomerCommand>(), It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<Result<CustomerDetail>>(Result.Success(new CustomerDetail(id, "person", "Synthetic", null, null,
                22, true, 1, DateTimeOffset.UtcNow, true, false, [], [], DateTimeOffset.UtcNow))));
        using var actor = CrmApiTestHost.AsRole(host.Client, "Manager", "22");
        var response = await host.Client.PostAsJsonAsync("/api/counterparties/customers", new
        {
            requestId = Guid.NewGuid(),
            actor = new { userId = 999, isAdmin = true },
            input = new { kind = "person", displayName = "Synthetic", legalName = (string?)null, taxIdentity = (string?)null, externalIdentities = Array.Empty<object>() }
        });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/api/counterparties/customers/{id}"));
        host.Sender.Verify(x => x.Send(It.Is<CreateCustomerCommand>(c => c.Actor.UserId == 22 && !c.Actor.IsAdmin), It.IsAny<CancellationToken>()), Times.Once);
    }

}
