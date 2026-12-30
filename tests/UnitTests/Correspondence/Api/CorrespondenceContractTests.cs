using Correspondence.Api.DependencyInjection;
using Identity.Domain.Authorization;
using Identity.Domain.Authorization.Roles;
using UnitTests.TestSupport;

namespace UnitTests.Correspondence.Api;

/// <summary>Who may call what: cards need «Листування», sorting and the mailbox «Нерозібрані листи» (MAIL-001 R-16).</summary>
public sealed class CorrespondenceContractTests
{
    [TestCase("getCustomerLetters", "GET", "access:correspondence", null)]
    [TestCase("getLeadLetters", "GET", "access:correspondence", null)]
    [TestCase("getLetter", "GET", "access:correspondence", null)]
    [TestCase("getLetterAttachment", "GET", "access:correspondence", null)]
    [TestCase("getUnsortedLetters", "GET", "access:unsorted-letters", null)]
    [TestCase("getUnsortedLetter", "GET", "access:unsorted-letters", null)]
    [TestCase("getUnsortedLetterAttachment", "GET", "access:unsorted-letters", null)]
    [TestCase("attachLetter", "POST", "access:unsorted-letters", "edit")]
    [TestCase("hideLetters", "POST", "access:unsorted-letters", "edit")]
    [TestCase("returnLetters", "POST", "access:unsorted-letters", "edit")]
    [TestCase("getMyMailbox", "GET", "access:unsorted-letters", null)]
    [TestCase("connectMyMailbox", "POST", "access:unsorted-letters", "edit")]
    [TestCase("disconnectMyMailbox", "DELETE", "access:unsorted-letters", "edit")]
    public void Operation_needs_its_page(string operation, string method, string policy, string? action)
    {
        var endpoint = MappedEndpoints.Named(app => app.MapCorrespondenceEndpoints(), operation);
        Assert.Multiple(() =>
        {
            Assert.That(endpoint.Method, Is.EqualTo(method));
            Assert.That(endpoint.Policies, Is.EqualTo(new[] { policy }));
            Assert.That(endpoint.Action, Is.EqualTo(action));
            Assert.That(endpoint.Tag, Is.EqualTo("Correspondence"));
            Assert.That(endpoint.Anonymous, Is.False);
            Assert.That(ApiContract.OperationIds, Does.Contain(operation));
        });
    }

    [Test]
    public void Google_returns_to_an_open_address_that_checks_the_person_itself()
    {
        var endpoint = MappedEndpoints.Named(app => app.MapCorrespondenceEndpoints(), "mailboxGoogleCallback");
        Assert.That(endpoint.Anonymous, Is.True);
        Assert.That(endpoint.Route, Is.EqualTo("api/correspondence/mailbox/google-callback"));
    }

    [TestCase(AccessCatalog.Correspondence, "Листування", AccessAction.View)]
    [TestCase(AccessCatalog.UnsortedLetters, "Нерозібрані листи", AccessAction.View | AccessAction.Edit)]
    public void Managers_and_admin_have_both_pages_also_in_roles_saved_earlier(string key, string title, AccessAction actions)
    {
        var area = AccessCatalog.Find(key)!;
        Assert.Multiple(() =>
        {
            Assert.That((area.Title, area.Group, area.Actions), Is.EqualTo((title, "Менеджер сервісу", actions)));
            Assert.That(area.Defaults.Keys, Is.EquivalentTo(new[] { RoleNames.Admin, RoleNames.Manager }));
            Assert.That(area.DefaultsForSavedRoles, Is.True);
        });
    }
}
