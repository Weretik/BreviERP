using Identity.Domain.Authorization;
using Identity.Domain.Authorization.Roles;
using ManagerPayroll.Api.DependencyInjection;
using UnitTests.TestSupport;

namespace UnitTests.ManagerPayroll.Api;

/// <summary>SC-11: every operation needs the page «Зарплата менеджерів», which no role has by default (MPAY-001 R-11).</summary>
public sealed class ManagerPayrollContractTests
{
    [TestCase("getManagerPayrollMonth", "GET", null)]
    [TestCase("setManagerPayrollDays", "PUT", "edit")]
    [TestCase("getManagerPayrollRates", "GET", null)]
    [TestCase("setManagerPayrollRates", "PUT", "edit")]
    [TestCase("getManagerPayoutOptions", "GET", "create")]
    [TestCase("createManagerPayout", "POST", "create")]
    [TestCase("cancelManagerPayout", "DELETE", "delete")]
    public void Operation_needs_the_page(string operation, string method, string? action)
    {
        var endpoint = MappedEndpoints.Named(app => app.MapManagerPayrollEndpoints(), operation);
        Assert.Multiple(() =>
        {
            Assert.That(endpoint.Method, Is.EqualTo(method));
            Assert.That(endpoint.Policies, Is.EqualTo(new[] { "access:manager-payroll" }));
            Assert.That(endpoint.Action, Is.EqualTo(action));
            Assert.That(ApiContract.OperationIds, Does.Contain(operation));
        });
    }

    [Test]
    public void Only_the_director_has_the_page_until_it_is_granted()
    {
        var area = AccessCatalog.Find(AccessCatalog.ManagerPayroll)!;
        Assert.Multiple(() =>
        {
            Assert.That(area.Group, Is.EqualTo("Менеджер сервісу"));
            Assert.That(area.Title, Is.EqualTo("Зарплата менеджерів"));
            Assert.That(area.Defaults, Is.Empty);
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Admin).ContainsKey(AccessCatalog.ManagerPayroll), Is.False);
            Assert.That(area.LabelOf(AccessAction.Create), Is.EqualTo("Відмічати виплати"));
            Assert.That(area.LabelOf(AccessAction.Delete), Is.EqualTo("Скасовувати виплати"));
        });
    }
}
