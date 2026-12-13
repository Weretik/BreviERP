using Identity.Domain.Authorization;
using Identity.Domain.Authorization.Roles;

namespace UnitTests.Telephony.Api;

/// <summary>«Права доступу» for calls and Binotel settings (TEL-001 R-11).</summary>
public sealed class TelephonyAccessTests
{
    [Test]
    public void Managers_and_admin_see_calls()
    {
        var area = AccessCatalog.Find(AccessCatalog.Calls)!;
        Assert.Multiple(() =>
        {
            Assert.That(area.Title, Is.EqualTo("Дзвінки"));
            Assert.That(area.Group, Is.EqualTo("Менеджер сервісу"));
            Assert.That(area.Actions, Is.EqualTo(AccessAction.View));
            Assert.That(area.Defaults.Keys, Is.EquivalentTo(new[] { RoleNames.Admin, RoleNames.Manager }));
            Assert.That(area.LabelOf(AccessAction.View), Is.EqualTo("Бачить дзвінки клієнта і слухає записи"));
        });
    }

    [Test]
    public void Only_admin_sets_up_binotel()
    {
        var area = AccessCatalog.Find(AccessCatalog.TelephonySettings)!;
        Assert.Multiple(() =>
        {
            Assert.That(area.Title, Is.EqualTo("Телефонія Binotel"));
            Assert.That(area.Actions, Is.EqualTo(AccessAction.View | AccessAction.Edit));
            Assert.That(area.Defaults.Keys, Is.EquivalentTo(new[] { RoleNames.Admin }));
            Assert.That(area.LabelOf(AccessAction.Edit), Is.EqualTo("Прив'язувати внутрішні номери до менеджерів"));
        });
    }
}
