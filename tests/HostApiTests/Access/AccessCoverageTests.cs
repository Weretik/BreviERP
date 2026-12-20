using System.Text.RegularExpressions;
using Identity.Domain.Authorization;

namespace HostApiTests.Access;

/// <summary>
/// Every endpoint is in «Права доступу» (access audit 2026-12-20): each <c>access:</c> policy of
/// <c>Endpoints.snapshot.txt</c> names a page of <see cref="AccessCatalog"/>, every page but the home desks guards at least
/// one endpoint, and an endpoint without a page is public, a system page of Admin, or one of the few signed-in basics.
/// </summary>
public sealed partial class AccessCoverageTests
{
    /// <summary>Endpoints any signed-in person needs: the session and signing out.</summary>
    private static readonly string[] SignedInBasics = ["getSessionAccess", "getCurrentSession", "logoutCookieSession"];

    [Test]
    public void Every_access_policy_names_a_page_of_the_catalogue()
    {
        var unknown = UsedPages().Where(page => AccessCatalog.Find(page) is null).ToList();

        Assert.That(unknown, Is.Empty, "Add the page to AccessCatalog or fix the policy name.");
    }

    [Test]
    public void Every_page_but_the_desks_guards_an_endpoint()
    {
        var used = UsedPages().ToHashSet(StringComparer.Ordinal);
        var idle = AccessCatalog.Areas
            .Select(area => area.Key)
            .Where(key => !key.StartsWith("desk-", StringComparison.Ordinal) && !used.Contains(key))
            .ToList();

        Assert.That(idle, Is.Empty, "A page of «Права доступу» that guards nothing cannot be given or taken away.");
    }

    [Test]
    public void An_endpoint_without_a_page_is_public_admin_only_or_a_signed_in_basic()
    {
        var unguarded = Lines()
            .Select(line => line.Split(" | "))
            .Where(parts => parts.Length == 3)
            .Where(parts => !parts[2].Contains("anonymous", StringComparison.Ordinal)
                && !parts[2].Contains("policy:", StringComparison.Ordinal)
                && !parts[2].Contains("roles:", StringComparison.Ordinal)
                && !SignedInBasics.Contains(parts[1]))
            .Select(parts => parts[0])
            .ToList();

        Assert.That(unguarded, Is.Empty, "Give the endpoint an access:<page> policy and add the page to «Права доступу».");
    }

    [TestCase("POST api/counterparties/customers/{customerId:guid}/contacts")]
    [TestCase("POST api/counterparties/customers/{customerId:guid}/notes")]
    public void Adding_a_contact_or_a_note_is_counterparties_edit(string route)
    {
        var line = Lines().Single(x => x.StartsWith(route + " | ", StringComparison.Ordinal));

        Assert.That(line, Does.EndWith("policy:access:counterparties,action:edit"));
    }

    private static IEnumerable<string> UsedPages() =>
        Lines()
            .SelectMany(line => AccessPolicy().Matches(line))
            .SelectMany(match => match.Groups["pages"].Value.Split('|'))
            .Select(page => page.Split(':')[0])
            .Distinct(StringComparer.Ordinal);

    private static string[] Lines() =>
        File.ReadAllLines(Path.Combine(Root(), "tests", "HostApiTests", "Endpoints.snapshot.txt"));

    private static string Root()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BreviERP.sln")))
            directory = directory.Parent;
        return directory!.FullName;
    }

    [GeneratedRegex(@"policy:access:(?<pages>[a-z\-|:]+)")]
    private static partial Regex AccessPolicy();
}
