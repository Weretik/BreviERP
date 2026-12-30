using Deals.Api.DependencyInjection;
using Identity.Domain.Authorization;
using Identity.Domain.Authorization.Roles;
using UnitTests.TestSupport;

namespace UnitTests.Deals.Api;

/// <summary>
/// «Угоди» operations need the deals page; create, edit and delete are its actions (DEAL-001 R-09, DEAL-002 D7, DEAL-003 D5).
/// </summary>
public sealed class DealsContractTests
{
    [TestCase("getDeals", "GET", null)]
    [TestCase("getDeal", "GET", null)]
    [TestCase("getDealOptions", "GET", null)]
    [TestCase("createDeal", "POST", "create")]
    [TestCase("editDeal", "PUT", "edit")]
    [TestCase("importDealsFromKeepinCrm", "POST", "edit")]
    [TestCase("deleteDeal", "DELETE", "delete")]
    [TestCase("getDealLinks", "GET", null)]
    [TestCase("saveDealStages", "PUT", "edit")]
    [TestCase("getMonthSales", "GET", null)]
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
    public void Admin_does_everything_and_managers_view_create_and_edit_deals()
    {
        var area = AccessCatalog.Find(AccessCatalog.Deals)!;
        var all = AccessAction.View | AccessAction.Create | AccessAction.Edit | AccessAction.Delete;
        var manager = AccessAction.View | AccessAction.Create | AccessAction.Edit;
        Assert.Multiple(() =>
        {
            Assert.That(area.Group, Is.EqualTo("Менеджер сервісу"));
            Assert.That(area.Title, Is.EqualTo("Угоди"));
            Assert.That(area.Actions, Is.EqualTo(all));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Admin)[AccessCatalog.Deals], Is.EqualTo(all));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Manager)[AccessCatalog.Deals], Is.EqualTo(manager));
            Assert.That(area.Defaults.Keys, Is.EquivalentTo(new[] { RoleNames.Admin, RoleNames.Manager }));
            Assert.That(area.LabelOf(AccessAction.Create), Is.EqualTo("Створювати угоди"));
            Assert.That(area.LabelOf(AccessAction.Edit),
                Is.EqualTo("Змінювати угоди, етапи угод і оновлювати угоди з KeepinCRM"));
            Assert.That(area.LabelOf(AccessAction.Delete), Is.EqualTo("Видаляти угоди"));
        });
    }
}
