using Deals.Api.DependencyInjection;
using Identity.Domain.Authorization;
using Identity.Domain.Authorization.Roles;
using UnitTests.TestSupport;

namespace UnitTests.Deals.Api;

/// <summary>«Угоди» operations need the deals page; the import is its edit action (DEAL-001 R-09).</summary>
public sealed class DealsContractTests
{
    [TestCase("getDeals", "GET", null)]
    [TestCase("getDeal", "GET", null)]
    [TestCase("importDealsFromKeepinCrm", "POST", "edit")]
    public void Operation_needs_the_deals_page(string operation, string method, string? action)
    {
        var endpoint = MappedEndpoints.Named(app => app.MapDealsEndpoints(), operation);
        Assert.Multiple(() =>
        {
            Assert.That(endpoint.Method, Is.EqualTo(method));
            Assert.That(endpoint.Policies, Is.EqualTo(new[] { "access:deals" }));
            Assert.That(endpoint.Action, Is.EqualTo(action));
            Assert.That(endpoint.Tag, Is.EqualTo("Deals"));
            Assert.That(ApiContract.OperationIds, Does.Contain(operation));
        });
    }

    [Test]
    public void The_page_is_view_for_managers_and_the_import_only_for_admin()
    {
        var area = AccessCatalog.Find(AccessCatalog.Deals)!;
        Assert.Multiple(() =>
        {
            Assert.That(area.Group, Is.EqualTo("Менеджер сервісу"));
            Assert.That(area.Title, Is.EqualTo("Угоди"));
            Assert.That(area.Actions, Is.EqualTo(AccessAction.View | AccessAction.Edit));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Admin)[AccessCatalog.Deals], Is.EqualTo(area.Actions));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Manager)[AccessCatalog.Deals], Is.EqualTo(AccessAction.View));
            Assert.That(area.Defaults.Keys, Is.EquivalentTo(new[] { RoleNames.Admin, RoleNames.Manager }));
            Assert.That(area.LabelOf(AccessAction.Edit), Is.EqualTo("Оновлювати угоди з KeepinCRM"));
        });
    }
}
