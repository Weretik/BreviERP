using Identity.Application.Security.Access;
using Identity.Domain.Authorization;
using Identity.Domain.Authorization.Roles;
using Identity.Infrastructure.Integrations.AspNetIdentity.Access;
using Identity.Infrastructure.Migrations;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace UnitTests.Identity;

/// <summary>
/// «Медіатека» (CAT-020, 2026-12-09 owner request): the menu group holds «Бібліотека фото», «Паспорти моделей» and
/// «Файли виробничих завдань», each its own page of «Права доступу»; the workshop head sees passports and task files.
/// </summary>
[TestFixture]
public sealed class MediaMenuAccessTests
{
    [Test]
    public void The_media_group_has_photos_passports_and_task_files_in_menu_order()
    {
        var pages = AccessCatalog.Areas.Where(x => x.Group == "Медіатека").Select(x => (x.Key, x.Title)).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(pages, Is.EqualTo(new[]
            {
                (AccessCatalog.Media, "Бібліотека фото"),
                (AccessCatalog.ModelPassports, "Паспорти моделей"),
                (AccessCatalog.ProductionFiles, "Файли виробничих завдань")
            }));
            Assert.That(AccessCatalog.Areas.Any(x => x.Group == "Фото"), Is.False);
            Assert.That(AccessCatalog.Find(AccessCatalog.ModelPassports)!.Actions, Is.EqualTo(AccessAction.View));
            Assert.That(AccessCatalog.Find(AccessCatalog.ProductionFiles)!.Actions, Is.EqualTo(AccessAction.View));
        });
    }

    [Test]
    public void The_workshop_head_sees_passports_and_task_files_but_not_the_photo_library()
    {
        var chief = AccessCatalog.DefaultsOf(RoleNames.WorkshopChief);

        Assert.Multiple(() =>
        {
            Assert.That(chief[AccessCatalog.ModelPassports], Is.EqualTo(AccessAction.View));
            Assert.That(chief[AccessCatalog.ProductionFiles], Is.EqualTo(AccessAction.View));
            Assert.That(chief, Does.Not.ContainKey(AccessCatalog.Media));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Manager)[AccessCatalog.ModelPassports], Is.EqualTo(AccessAction.View));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Manager)[AccessCatalog.ProductionFiles], Is.EqualTo(AccessAction.View));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Seo)[AccessCatalog.ModelPassports], Is.EqualTo(AccessAction.View));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Seo), Does.Not.ContainKey(AccessCatalog.ProductionFiles));
            Assert.That(AccessCatalog.DefaultsOf(RoleNames.Accountant), Does.Not.ContainKey(AccessCatalog.ModelPassports));
        });
    }

    [Test]
    public void A_workshop_head_role_saved_before_the_new_pages_gets_them()
    {
        var saved = AccessGrantSource.Parse("""{"production-orders":15,"work-log":7}""", RoleNames.WorkshopChief);
        var unticked = AccessGrantSource.Parse("""{"production-orders":15,"model-passports":0}""", RoleNames.WorkshopChief);

        Assert.Multiple(() =>
        {
            Assert.That(saved[AccessCatalog.ModelPassports], Is.EqualTo(AccessAction.View));
            Assert.That(saved[AccessCatalog.ProductionFiles], Is.EqualTo(AccessAction.View));
            Assert.That(unticked, Does.Not.ContainKey(AccessCatalog.ModelPassports), "the director's untick stays");
        });
    }

    [Test]
    public void A_policy_may_name_several_pages_and_any_of_them_lets_the_request_through()
    {
        var parsed = AccessPolicies.Parse(AccessPolicies.ForAny(AccessCatalog.Media, AccessCatalog.ModelPassports));

        Assert.Multiple(() =>
        {
            Assert.That(AccessPolicies.ForAny(AccessCatalog.Media, AccessCatalog.ModelPassports),
                Is.EqualTo("access:media|model-passports"));
            Assert.That(parsed?.Areas.Select(x => x.Key), Is.EqualTo(new[] { AccessCatalog.Media, AccessCatalog.ModelPassports }));
            Assert.That(parsed?.Area.Key, Is.EqualTo(AccessCatalog.Media));
            Assert.That(AccessPolicies.Parse("access:media|nope"), Is.Null);
            Assert.That(AccessPolicies.Parse("access:media|"), Is.Null);
            Assert.That(AccessPolicies.Parse("access:quotes")?.Areas.Single().Key, Is.EqualTo(AccessCatalog.Quotes));
        });
    }

    [Test]
    public void A_saved_role_that_saw_photos_or_tasks_keeps_seeing_passports_and_task_files()
    {
        var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
        new TestableMigration().RunUp(builder);
        var sql = builder.Operations.OfType<SqlOperation>().Select(x => x.Sql).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(sql, Has.Length.EqualTo(2));
            Assert.That(sql[0], Does.Contain("'{model-passports}', '1'").And.Contain("((grants->>'media')::int & 1) = 1")
                .And.Contain("NOT grants ? 'model-passports'"));
            Assert.That(sql[1], Does.Contain("'{production-files}', '1'")
                .And.Contain("((grants->>'production-orders')::int & 1) = 1").And.Contain("NOT grants ? 'production-files'"));
        });
    }

    private sealed class TestableMigration : GrantMediaMenuPages
    {
        public void RunUp(MigrationBuilder builder) => Up(builder);
    }
}
