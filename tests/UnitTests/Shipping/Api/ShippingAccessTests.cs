using Identity.Domain.Authorization;
using Identity.Domain.Authorization.Roles;

namespace UnitTests.Shipping.Api;

/// <summary>«Права доступу» for «Відправки» and «Нова пошта» (SHP-001 R-08, R-09).</summary>
public sealed class ShippingAccessTests
{
    [Test]
    public void Managers_and_admin_keep_shipments_of_clients()
    {
        var area = AccessCatalog.Find(AccessCatalog.Shipments)!;
        Assert.Multiple(() =>
        {
            Assert.That(area.Title, Is.EqualTo("Відправки"));
            Assert.That(area.Group, Is.EqualTo("Менеджер сервісу"));
            Assert.That(area.Actions,
                Is.EqualTo(AccessAction.View | AccessAction.Create | AccessAction.Edit | AccessAction.Delete));
            Assert.That(area.Defaults.Keys, Is.EquivalentTo(new[] { RoleNames.Admin, RoleNames.Manager }));
            Assert.That(area.LabelOf(AccessAction.Create), Is.EqualTo("Додавати адреси і ТТН"));
        });
    }

    [Test]
    public void Only_admin_sees_the_nova_poshta_connection()
    {
        var area = AccessCatalog.Find(AccessCatalog.NovaPoshtaSettings)!;
        Assert.Multiple(() =>
        {
            Assert.That(area.Title, Is.EqualTo("Нова пошта"));
            Assert.That(area.Actions, Is.EqualTo(AccessAction.View));
            Assert.That(area.Defaults.Keys, Is.EquivalentTo(new[] { RoleNames.Admin }));
        });
    }
}
