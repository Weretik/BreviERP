using System.Security.Claims;
using Identity.Api.Access;
using Identity.Application.Security.Access;
using Identity.Domain.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace HostApiTests.Access;

/// <summary>The «Права доступу» check: the director always passes; others need «Перегляд» and the asked action.</summary>
public sealed class AccessRequirementHandlerTests
{
    [TestCase("Director", "quotes", "DELETE", true)]
    [TestCase("Manager", "quotes", "GET", true)]
    [TestCase("Manager", "quotes", "POST", true)]
    [TestCase("Manager", "quotes", "DELETE", false)]
    [TestCase("Manager", "payroll", "GET", false)]
    [TestCase("WorkshopChief", "fabric-stock", "POST", true)]
    [TestCase("Accountant", "products", "GET", true)]
    [TestCase("Accountant", "products", "PUT", false)]
    [TestCase("custom-1a2b3c", "products", "GET", false)]
    public async Task Default_rights_decide(string role, string area, string method, bool allowed)
    {
        Assert.That(await CheckAsync(new DefaultAccessGrantSource(), role, area, method), Is.EqualTo(allowed));
    }

    [Test]
    public async Task Saved_rights_replace_the_defaults_and_need_view()
    {
        var saved = new FixedGrants(new Dictionary<string, AccessAction>
        {
            [AccessCatalog.Products] = AccessAction.View | AccessAction.Delete,
            [AccessCatalog.Media] = AccessAction.Edit
        });

        Assert.Multiple(async () =>
        {
            Assert.That(await CheckAsync(saved, "custom-1a2b3c", "products", "DELETE"), Is.True);
            Assert.That(await CheckAsync(saved, "custom-1a2b3c", "products", "PUT"), Is.False);
            Assert.That(await CheckAsync(saved, "custom-1a2b3c", "media", "PUT"), Is.False);
        });
    }

    // CAT-020: a passport PDF is read from «Бібліотека фото» or «Паспорти моделей»; the workshop head has only the second.
    [TestCase("WorkshopChief", "GET", true)]
    [TestCase("WorkshopChief", "POST", false)]
    [TestCase("Manager", "POST", true)]
    [TestCase("Accountant", "GET", false)]
    public async Task Any_page_of_a_shared_read_lets_the_request_through(string role, string method, bool allowed)
    {
        var provider = new AccessPolicyProvider(Microsoft.Extensions.Options.Options.Create(new AuthorizationOptions()));
        var policy = await provider.GetPolicyAsync(AccessPolicies.ForAny(AccessCatalog.Media, AccessCatalog.ModelPassports));
        var requirement = policy!.Requirements.OfType<AccessRequirement>().Single();

        Assert.That(await CheckAsync(new DefaultAccessGrantSource(), role, requirement, method), Is.EqualTo(allowed));
    }

    private static Task<bool> CheckAsync(IAccessGrantSource source, string role, string area, string method) =>
        CheckAsync(source, role, new AccessRequirement(area, null), method);

    private static async Task<bool> CheckAsync(IAccessGrantSource source, string role, AccessRequirement requirement,
        string method)
    {
        var http = new DefaultHttpContext();
        http.Request.Method = method;
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "Test"));
        var context = new AuthorizationHandlerContext([requirement], user, http);
        await new AccessRequirementHandler(source, new HttpContextAccessor()).HandleAsync(context);
        return context.HasSucceeded;
    }

    private sealed class FixedGrants(IReadOnlyDictionary<string, AccessAction> grants) : IAccessGrantSource
    {
        public Task<IReadOnlyDictionary<string, AccessAction>> GrantsOfAsync(
            IReadOnlyCollection<string> roles,
            CancellationToken cancellationToken = default) => Task.FromResult(grants);
    }
}
