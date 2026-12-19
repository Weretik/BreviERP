using System.Xml.Linq;
namespace ArchitectureTests.Modules.Office.ClientCard;

/// <summary>
/// «Відправки» (SHP-001, ADR-0027) use only Counterparties.Contracts (clients) from an Infrastructure adapter and
/// ActivityLog.Contracts («Журнал дій») from Application, and own the shipping schema.
/// </summary>
public sealed class ShippingDependencyTests
{
    private static readonly string[] OtherModules = ["Catalog", "Reference", "Identity", "Counterparties", "Crm", "Deals", "Telephony", "Accounting", "Media", "Purchasing", "Warehouse", "Reminders", "Production", "Ai", "Content", "Scheduling", "ActivityLog"];

    [Test]
    public void ShippingLayersReferenceOnlyBuildingBlocksLowerLayersAndTwoContracts()
    {
        var root = Root();
        foreach (var layer in new[] { "Domain", "Application", "Infrastructure", "Api" })
        {
            var project = Path.Combine(root, "src", "Modules", "Shipping", $"Shipping.{layer}", $"Shipping.{layer}", $"Shipping.{layer}.csproj");
            var references = XDocument.Load(project).Descendants("ProjectReference").Select(x => x.Attribute("Include")!.Value.Replace('\\', '/')).ToArray();
            var others = references.Where(x => OtherModules.Any(module => x.Contains($"/{module}/"))).ToArray();
            string[] expected = layer switch
            {
                "Application" => ["../../../ActivityLog/ActivityLog.Contracts/ActivityLog.Contracts/ActivityLog.Contracts.csproj"],
                "Infrastructure" => ["../../../Counterparties/Counterparties.Contracts/Counterparties.Contracts/Counterparties.Contracts.csproj"],
                _ => []
            };
            Assert.That(others, Is.EquivalentTo(expected), layer);
            if (layer == "Domain") Assert.That(references.All(x => x.Contains("BuildingBlocks.Domain")), Is.True);
            if (layer == "Application") Assert.That(references.Any(x => x.Contains("Infrastructure") || x.Contains("Shipping.Api")), Is.False);
        }
    }

    [Test]
    public void NoOtherModuleReferencesShipping()
    {
        var modules = Path.Combine(Root(), "src", "Modules");
        var offending = Directory.GetFiles(modules, "*.csproj", SearchOption.AllDirectories)
            .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}Shipping{Path.DirectorySeparatorChar}"))
            .Where(x => File.ReadAllText(x).Contains("Shipping.", StringComparison.Ordinal))
            .Select(x => Path.GetRelativePath(modules, x))
            .ToArray();
        Assert.That(offending, Is.Empty);
    }

    [Test]
    public void ShippingDbContextOwnsItsSchemaAndMigrationHistory()
    {
        var infrastructure = Path.Combine(Root(), "src", "Modules", "Shipping", "Shipping.Infrastructure", "Shipping.Infrastructure");
        var context = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "ShippingDbContext.cs"));
        var registration = File.ReadAllText(Path.Combine(infrastructure, "DependencyInjection", "ShippingInfrastructureExtensions.cs"));
        var factory = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "ShippingDbContextFactory.cs"));
        Assert.That(context, Does.Contain("Schema = \"shipping\"").And.Contain("HasDefaultSchema(Schema)"));
        Assert.That(registration, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", ShippingDbContext.Schema)"));
        Assert.That(factory, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", ShippingDbContext.Schema)"));
    }

    private static string Root()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "BreviERP.sln"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        return root!.FullName;
    }
}
