using System.Xml.Linq;
namespace ArchitectureTests.Modules.Office;

/// <summary>
/// «Угоди» (DEAL-001, DEAL-003) use only Counterparties.Contracts and Identity.Contracts (the client and staff lookup
/// adapters in Infrastructure) and own the deals schema.
/// </summary>
public sealed class DealsDependencyTests
{
    private static readonly string[] OtherModules = ["Catalog", "Reference", "Identity", "Counterparties", "Crm", "Accounting", "Media", "Purchasing", "Warehouse", "Reminders", "Production", "Ai", "Content", "Scheduling", "ActivityLog"];

    [Test]
    public void DealsLayersReferenceOnlyBuildingBlocksLowerLayersAndOtherContracts()
    {
        var root = Root();
        foreach (var layer in new[] { "Domain", "Application", "Infrastructure", "Api" })
        {
            var project = Path.Combine(root, "src", "Modules", "Deals", $"Deals.{layer}", $"Deals.{layer}", $"Deals.{layer}.csproj");
            var references = XDocument.Load(project).Descendants("ProjectReference").Select(x => x.Attribute("Include")!.Value.Replace('\\', '/')).ToArray();
            var others = references.Where(x => OtherModules.Any(module => x.Contains($"/{module}/"))).ToArray();
            if (layer == "Infrastructure")
                Assert.That(others, Is.EqualTo(new[]
                {
                    "../../../Counterparties/Counterparties.Contracts/Counterparties.Contracts/Counterparties.Contracts.csproj",
                    "../../../Identity/Identity.Contracts/Identity.Contracts/Identity.Contracts.csproj",
                    // REC-001: Deals implements the deal-totals port that Accounting declares (ADR-0019).
                    "../../../Accounting/Accounting.Contracts/Accounting.Contracts/Accounting.Contracts.csproj"
                }), layer);
            else
                Assert.That(others, Is.Empty, layer);
            if (layer == "Domain") Assert.That(references.All(x => x.Contains("BuildingBlocks.Domain")), Is.True);
            if (layer == "Application") Assert.That(references.Any(x => x.Contains("Infrastructure") || x.Contains("Deals.Api")), Is.False);
        }
    }

    [Test]
    public void DealsDbContextOwnsItsSchemaAndMigrationHistory()
    {
        var infrastructure = Path.Combine(Root(), "src", "Modules", "Deals", "Deals.Infrastructure", "Deals.Infrastructure");
        var context = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "DealsDbContext.cs"));
        var registration = File.ReadAllText(Path.Combine(infrastructure, "DependencyInjection", "DealsInfrastructureExtensions.cs"));
        var factory = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "DealsDbContextFactory.cs"));
        Assert.That(context, Does.Contain("Schema = \"deals\"").And.Contain("HasDefaultSchema(Schema)"));
        Assert.That(registration, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", DealsDbContext.Schema)"));
        Assert.That(factory, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", DealsDbContext.Schema)"));
    }

    /// <summary>DEAL-001 D4: everything KeepinCRM-specific sits in folders named KeepinCrm, so it can be deleted later.</summary>
    [Test]
    public void KeepinCrmCodeLivesOnlyInKeepinCrmFolders()
    {
        var module = Path.Combine(Root(), "src", "Modules", "Deals");
        var offending = Directory.GetFiles(module, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(f => Path.GetFileName(f).StartsWith("KeepinCrm", StringComparison.Ordinal) || Path.GetFileName(f).Contains(".KeepinCrm.", StringComparison.Ordinal))
            .Where(f => !Path.GetRelativePath(module, f).Split(Path.DirectorySeparatorChar).Any(part => part.Contains("KeepinCrm", StringComparison.Ordinal) && part != Path.GetFileName(f)))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}Adapters{Path.DirectorySeparatorChar}Counterparties{Path.DirectorySeparatorChar}"))
            .Select(f => Path.GetRelativePath(module, f))
            .ToArray();
        Assert.That(offending, Is.Empty);
    }

    private static string Root()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "BreviERP.sln"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        return root!.FullName;
    }
}
