using System.Net.Http.Json;
using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

using HostApiTests.TestSupport;

namespace HostApiTests.Access;

/// <summary>
/// Access rules of every real module controller: only sign-in, the Telegram webhook, the Gmail consent callback and the
/// public storefront categories and the public site catalog are open; everything else needs a signed-in user, and admin data needs a staff role.
/// </summary>
public sealed class ApiAccessTests
{
    private static readonly string[] PublicEndpoints =
    [
        "POST api/auth/cookie/login",
        "POST api/reminders/telegram/webhook",
        // Binotel: the token in the path is the authentication (TEL-001 D8).
        "POST api/telephony/binotel/webhook/{token}",
        // Cloud Scheduler: the endpoint checks the Google OIDC token itself (SCH-001 R-10).
        "POST internal/scheduler/tick",
        "GET api/crm/mailboxes/google-callback",
        "GET api/reference/product-categories/store/{language}",
        "GET api/public/catalog/tree",
        "GET api/public/catalog/products",
        "GET api/public/catalog/products/{slug}",
        "GET api/public/catalog/product-slugs",
        "GET api/public/catalog/categories",
        "GET api/public/catalog/categories/{slug}",
        "GET api/public/catalog/category-slugs",
        "GET api/public/articles",
        "GET api/public/articles/{slug}",
        "GET api/public/redirects",
        "GET api/public/site-settings",
        "GET api/public/site-pages",
        "GET api/public/company",
        "GET api/public/galleries",
        "POST api/public/site-requests"
    ];

    [Test]
    public async Task Only_the_listed_endpoints_are_anonymous()
    {
        await using var host = await ApiTestHost.CreateAsync();

        var anonymous = host.ApiEndpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(ApiTestHost.Describe)
            .ToArray();

        TestContext.WriteLine($"Controller endpoints: {host.ApiEndpoints().Length}");
        Assert.That(host.ApiEndpoints().Length, Is.GreaterThan(50));
        Assert.That(anonymous, Is.EquivalentTo(PublicEndpoints));
    }

    [Test]
    public async Task Every_other_endpoint_needs_a_role_or_policy_except_own_session_actions()
    {
        await using var host = await ApiTestHost.CreateAsync();
        string[] signedInOnly = ["GET api/auth/session/me", "GET api/auth/session/access", "POST api/auth/cookie/logout"];

        var withoutStaffRule = host.ApiEndpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .Where(endpoint => !endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
                .Any(data => !string.IsNullOrEmpty(data.Policy) || !string.IsNullOrEmpty(data.Roles)))
            .Select(ApiTestHost.Describe)
            .Except(signedInOnly)
            .ToArray();

        Assert.That(withoutStaffRule, Is.Empty);
    }

    // CP-001: suppliers moved to «Контрагенти»; the old path is a release 1 alias with the same access.
    [TestCase(null, HttpStatusCode.Unauthorized, "/api/counterparties/suppliers/1")]
    [TestCase("User", HttpStatusCode.Forbidden, "/api/counterparties/suppliers/1")]
    [TestCase(null, HttpStatusCode.Unauthorized, "/api/reference/suppliers/1")]
    [TestCase("User", HttpStatusCode.Forbidden, "/api/reference/suppliers/1")]
    public async Task Admin_catalogue_write_rejects_anonymous_and_non_staff(string? role, HttpStatusCode expected, string path)
    {
        await using var host = await ApiTestHost.CreateAsync();
        if (role is not null)
            host.Client.DefaultRequestHeaders.Add("X-Fixture-Role", role);

        var response = await host.Client.DeleteAsync(path);

        Assert.That(response.StatusCode, Is.EqualTo(expected));
    }

    [Test]
    public async Task Manager_cannot_open_the_users_page_api()
    {
        await using var host = await ApiTestHost.CreateAsync();
        host.Client.DefaultRequestHeaders.Add("X-Fixture-Role", "Manager");

        var response = await host.Client.GetAsync("/api/admin/users");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [TestCase("Admin")]
    [TestCase("Manager")]
    public async Task Only_the_director_and_the_accountant_open_purchase_invoices(string role)
    {
        await using var host = await ApiTestHost.CreateAsync();
        host.Client.DefaultRequestHeaders.Add("X-Fixture-Role", role);

        var response = await host.Client.GetAsync("/api/purchasing/invoices/sync-state");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Every_policy_an_endpoint_names_exists()
    {
        await using var host = await ApiTestHost.CreateAsync();
        var provider = host.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        var names = host.ApiEndpoints()
            .SelectMany(endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>())
            .Select(data => data.Policy)
            .OfType<string>()
            .Distinct()
            .ToArray();

        var missing = new List<string>();
        foreach (var name in names)
        {
            if (await provider.GetPolicyAsync(name) is null) missing.Add(name);
        }

        Assert.That(missing, Is.Empty);
    }

    // «Права доступу» defaults keep the old rules (client corrections item 11).
    [TestCase("WorkshopChief", "GET", "/api/crm/quotes")]
    [TestCase("Manager", "GET", "/api/production/staff")]
    [TestCase("Accountant", "GET", "/api/crm/tasks")]
    [TestCase("Admin", "DELETE", "/api/crm/quotes/1?version=1")]
    [TestCase("Manager", "GET", "/api/crm/quotes/legacy-archive")]
    [TestCase("Admin", "GET", "/api/accounting/overview")]
    [TestCase("custom-1a2b3c", "GET", "/api/crm/quotes")]
    [TestCase("Manager", "GET", "/api/admin/access")]
    // ACC-002: managing tasks and the embroidery cost are their own pages; product photos follow «Товари».
    [TestCase("Manager", "POST", "/api/crm/tasks")]
    [TestCase("Manager", "GET", "/api/crm/tasks/assignees")]
    [TestCase("Manager", "DELETE", "/api/crm/tasks/1")]
    [TestCase("Manager", "GET", "/api/crm/embroidery/settings")]
    [TestCase("Seo", "PUT", "/api/v1/products/1/photos")]
    [TestCase("Accountant", "PUT", "/api/v1/pricing/ppe/supplier-prices/x")]
    // CAT-020 «Медіатека»: the workshop head sees passports and task files, not the photo library or its writes.
    [TestCase("WorkshopChief", "GET", "/api/media/folders")]
    [TestCase("WorkshopChief", "POST", "/api/media/files/move")]
    [TestCase("WorkshopChief", "DELETE", "/api/media/files/1")]
    [TestCase("Accountant", "GET", "/api/media/files/1/content")]
    [TestCase("Seo", "GET", "/api/production/files")]
    [TestCase("Seo", "GET", "/api/production/files/1/content")]
    public async Task A_role_without_the_right_gets_403(string role, string method, string path)
    {
        await using var host = await ApiTestHost.CreateAsync();
        host.Client.DefaultRequestHeaders.Add("X-Fixture-Role", role);

        var response = await host.Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    // CAT-020: «Паспорти моделей» lets the workshop head list documents, never the photos of «Бібліотека фото».
    [TestCase("/api/media/files")]
    [TestCase("/api/media/files?kind=photo")]
    public async Task The_workshop_head_cannot_list_photos(string path)
    {
        var (sender, recorder) = RecordingSender.Create(null);
        await using var host = await ApiTestHost.CreateAsync(sender);
        host.Client.DefaultRequestHeaders.Add("X-Fixture-Role", "WorkshopChief");

        var response = await host.Client.GetAsync(path);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(recorder.Messages, Is.Empty);
        });
    }

    // ACC-002: these switches used to do nothing because the server still asked for the Admin role.
    [TestCase("Manager", "DELETE", "/api/crm/embroidery/calculations/1")]
    [TestCase("Manager", "PUT", "/api/v1/products/1/photos")]
    [TestCase("Manager", "PUT", "/api/v1/pricing/ppe/supplier-prices/x")]
    [TestCase("WorkshopChief", "GET", "/api/media/files?kind=document")]
    [TestCase("WorkshopChief", "GET", "/api/media/files/1/content")]
    [TestCase("WorkshopChief", "GET", "/api/production/files")]
    [TestCase("WorkshopChief", "GET", "/api/production/files/1/content")]
    [TestCase("Seo", "GET", "/api/media/files?kind=document")]
    public async Task A_role_with_the_right_on_the_page_is_not_refused_by_role(string role, string method, string path)
    {
        var (sender, recorder) = RecordingSender.Create(null);
        await using var host = await ApiTestHost.CreateAsync(sender);
        host.Client.DefaultRequestHeaders.Add("X-Fixture-Role", role);
        var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = method is "DELETE" or "GET" ? null : JsonContent.Create(new { })
        };

        try
        {
            await host.Client.SendAsync(request);
        }
        catch (Exception)
        {
            // The recorder answers with no result, so the endpoint fails after authorization; only reaching it matters.
        }

        Assert.That(recorder.Messages, Is.Not.Empty, "the request was refused before it reached its handler");
    }
}
