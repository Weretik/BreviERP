using System.Xml.Linq;
namespace ArchitectureTests.Modules.Office.ClientCard;

/// <summary>
/// «Дзвінки» (TEL-001, ADR-0025) use only Counterparties.Contracts (client phones) and Identity.Contracts (staff names),
/// both from Infrastructure adapters, and own the telephony schema.
/// </summary>
public sealed class TelephonyDependencyTests
{
    private static readonly string[] OtherModules = ["Catalog", "Reference", "Identity", "Counterparties", "Crm", "Deals", "Accounting", "Media", "Purchasing", "Warehouse", "Reminders", "Production", "Ai", "Content", "Scheduling", "ActivityLog"];

    [Test]
    public void TelephonyLayersReferenceOnlyBuildingBlocksLowerLayersAndTwoContracts()
    {
        var root = Root();
        foreach (var layer in new[] { "Domain", "Application", "Infrastructure", "Api" })
        {
            var project = Path.Combine(root, "src", "Modules", "Telephony", $"Telephony.{layer}", $"Telephony.{layer}", $"Telephony.{layer}.csproj");
            var references = XDocument.Load(project).Descendants("ProjectReference").Select(x => x.Attribute("Include")!.Value.Replace('\\', '/')).ToArray();
            var others = references.Where(x => OtherModules.Any(module => x.Contains($"/{module}/"))).ToArray();
            if (layer == "Infrastructure")
                Assert.That(others, Is.EquivalentTo(new[]
                {
                    "../../../Counterparties/Counterparties.Contracts/Counterparties.Contracts/Counterparties.Contracts.csproj",
                    "../../../Identity/Identity.Contracts/Identity.Contracts/Identity.Contracts.csproj"
                }), layer);
            else
                Assert.That(others, Is.Empty, layer);
            if (layer == "Domain") Assert.That(references.All(x => x.Contains("BuildingBlocks.Domain")), Is.True);
            if (layer == "Application") Assert.That(references.Any(x => x.Contains("Infrastructure") || x.Contains("Telephony.Api")), Is.False);
        }
    }

    [Test]
    public void NoOtherModuleReferencesTelephony()
    {
        var modules = Path.Combine(Root(), "src", "Modules");
        var offending = Directory.GetFiles(modules, "*.csproj", SearchOption.AllDirectories)
            .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}Telephony{Path.DirectorySeparatorChar}"))
            .Where(x => File.ReadAllText(x).Contains("Telephony.", StringComparison.Ordinal))
            .Select(x => Path.GetRelativePath(modules, x))
            .ToArray();
        Assert.That(offending, Is.Empty);
    }

    [Test]
    public void TelephonyDbContextOwnsItsSchemaAndMigrationHistory()
    {
        var infrastructure = Path.Combine(Root(), "src", "Modules", "Telephony", "Telephony.Infrastructure", "Telephony.Infrastructure");
        var context = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "TelephonyDbContext.cs"));
        var registration = File.ReadAllText(Path.Combine(infrastructure, "DependencyInjection", "TelephonyInfrastructureExtensions.cs"));
        var factory = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "TelephonyDbContextFactory.cs"));
        Assert.That(context, Does.Contain("Schema = \"telephony\"").And.Contain("HasDefaultSchema(Schema)"));
        Assert.That(registration, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", TelephonyDbContext.Schema)"));
        Assert.That(factory, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", TelephonyDbContext.Schema)"));
    }

    private static string Root()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "BreviERP.sln"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        return root!.FullName;
    }
}
