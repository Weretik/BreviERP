using System.Xml.Linq;
namespace ArchitectureTests.Modules.Office.ClientCard;

/// <summary>
/// «Листування» (MAIL-001, ADR-0028) uses only Counterparties.Contracts and Crm.Contracts (e-mails of cards) and
/// Identity.Contracts (mailbox owners), all from Infrastructure adapters, and owns the correspondence schema.
/// </summary>
public sealed class CorrespondenceDependencyTests
{
    private static readonly string[] OtherModules = ["Catalog", "Reference", "Identity", "Counterparties", "Crm", "Deals", "Accounting", "Media", "Purchasing", "Warehouse", "Reminders", "Production", "Ai", "Content", "Scheduling", "Telephony", "Shipping"];

    [Test]
    public void CorrespondenceLayersReferenceOnlyBuildingBlocksLowerLayersAndThreeContracts()
    {
        var root = Root();
        foreach (var layer in new[] { "Domain", "Application", "Infrastructure", "Api" })
        {
            var project = Path.Combine(root, "src", "Modules", "Correspondence", $"Correspondence.{layer}", $"Correspondence.{layer}", $"Correspondence.{layer}.csproj");
            var references = XDocument.Load(project).Descendants("ProjectReference").Select(x => x.Attribute("Include")!.Value.Replace('\\', '/')).ToArray();
            var others = references.Where(x => OtherModules.Any(module => x.Contains($"/{module}/"))).ToArray();
            if (layer == "Infrastructure")
                Assert.That(others, Is.EquivalentTo(new[]
                {
                    "../../../Counterparties/Counterparties.Contracts/Counterparties.Contracts/Counterparties.Contracts.csproj",
                    "../../../Crm/Crm.Contracts/Crm.Contracts/Crm.Contracts.csproj",
                    "../../../Identity/Identity.Contracts/Identity.Contracts/Identity.Contracts.csproj"
                }), layer);
            else
                Assert.That(others, Is.Empty, layer);
            if (layer == "Domain") Assert.That(references.All(x => x.Contains("BuildingBlocks.Domain")), Is.True);
            if (layer == "Application") Assert.That(references.Any(x => x.Contains("Infrastructure") || x.Contains("Correspondence.Api")), Is.False);
        }
    }

    [Test]
    public void NoOtherModuleReferencesCorrespondence()
    {
        var modules = Path.Combine(Root(), "src", "Modules");
        var offending = Directory.GetFiles(modules, "*.csproj", SearchOption.AllDirectories)
            .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}Correspondence{Path.DirectorySeparatorChar}"))
            .Where(x => File.ReadAllText(x).Contains("Correspondence.", StringComparison.Ordinal))
            .Select(x => Path.GetRelativePath(modules, x))
            .ToArray();
        Assert.That(offending, Is.Empty);
    }

    [Test]
    public void CorrespondenceDbContextOwnsItsSchemaAndMigrationHistory()
    {
        var infrastructure = Path.Combine(Root(), "src", "Modules", "Correspondence", "Correspondence.Infrastructure", "Correspondence.Infrastructure");
        var context = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "CorrespondenceDbContext.cs"));
        var registration = File.ReadAllText(Path.Combine(infrastructure, "DependencyInjection", "CorrespondenceInfrastructureExtensions.cs"));
        var factory = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "CorrespondenceDbContextFactory.cs"));
        Assert.That(context, Does.Contain("Schema = \"correspondence\"").And.Contain("HasDefaultSchema(Schema)"));
        Assert.That(registration, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", CorrespondenceDbContext.Schema)"));
        Assert.That(factory, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", CorrespondenceDbContext.Schema)"));
    }

    private static string Root()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "BreviERP.sln"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        return root!.FullName;
    }
}
