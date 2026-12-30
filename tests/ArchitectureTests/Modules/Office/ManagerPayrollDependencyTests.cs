using System.Xml.Linq;
namespace ArchitectureTests.Modules.Office;

/// <summary>
/// «Зарплата менеджерів» (MPAY-001, ADR-0029) uses only the Contracts of Deals (sales), Identity (managers) and Accounting
/// (the expense) from Infrastructure adapters and ActivityLog.Contracts («Журнал дій») from Application, and owns the
/// manager_payroll schema.
/// </summary>
public sealed class ManagerPayrollDependencyTests
{
    private static readonly string[] OtherModules = ["Catalog", "Reference", "Identity", "Counterparties", "Crm", "Deals", "Telephony", "Accounting", "Media", "Purchasing", "Warehouse", "Reminders", "Production", "Ai", "Content", "Scheduling", "ActivityLog", "Shipping"];

    [Test]
    public void ManagerPayrollLayersReferenceOnlyBuildingBlocksLowerLayersAndFourContracts()
    {
        var root = Root();
        foreach (var layer in new[] { "Domain", "Application", "Infrastructure", "Api" })
        {
            var project = Path.Combine(root, "src", "Modules", "ManagerPayroll", $"ManagerPayroll.{layer}", $"ManagerPayroll.{layer}", $"ManagerPayroll.{layer}.csproj");
            var references = XDocument.Load(project).Descendants("ProjectReference").Select(x => x.Attribute("Include")!.Value.Replace('\\', '/')).ToArray();
            var others = references.Where(x => OtherModules.Any(module => x.Contains($"/{module}/"))).ToArray();
            string[] expected = layer switch
            {
                "Application" => ["../../../ActivityLog/ActivityLog.Contracts/ActivityLog.Contracts/ActivityLog.Contracts.csproj"],
                "Infrastructure" => ["../../../Deals/Deals.Contracts/Deals.Contracts/Deals.Contracts.csproj",
                    "../../../Identity/Identity.Contracts/Identity.Contracts/Identity.Contracts.csproj",
                    "../../../Accounting/Accounting.Contracts/Accounting.Contracts/Accounting.Contracts.csproj"],
                _ => []
            };
            Assert.That(others, Is.EquivalentTo(expected), layer);
            if (layer == "Domain") Assert.That(references.All(x => x.Contains("BuildingBlocks.Domain")), Is.True);
            if (layer == "Application") Assert.That(references.Any(x => x.Contains("Infrastructure") || x.Contains("ManagerPayroll.Api")), Is.False);
        }
    }

    [Test]
    public void NoOtherModuleReferencesManagerPayroll()
    {
        var modules = Path.Combine(Root(), "src", "Modules");
        var offending = Directory.GetFiles(modules, "*.csproj", SearchOption.AllDirectories)
            .Where(x => !x.Contains($"{Path.DirectorySeparatorChar}ManagerPayroll{Path.DirectorySeparatorChar}"))
            .Where(x => File.ReadAllText(x).Contains("ManagerPayroll.", StringComparison.Ordinal))
            .Select(x => Path.GetRelativePath(modules, x))
            .ToArray();
        Assert.That(offending, Is.Empty);
    }

    [Test]
    public void ManagerPayrollDbContextOwnsItsSchemaAndMigrationHistory()
    {
        var infrastructure = Path.Combine(Root(), "src", "Modules", "ManagerPayroll", "ManagerPayroll.Infrastructure", "ManagerPayroll.Infrastructure");
        var context = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "ManagerPayrollDbContext.cs"));
        var registration = File.ReadAllText(Path.Combine(infrastructure, "DependencyInjection", "ManagerPayrollInfrastructureExtensions.cs"));
        var factory = File.ReadAllText(Path.Combine(infrastructure, "Persistence", "ManagerPayrollDbContextFactory.cs"));
        Assert.That(context, Does.Contain("Schema = \"manager_payroll\"").And.Contain("HasDefaultSchema(Schema)"));
        Assert.That(registration, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", ManagerPayrollDbContext.Schema)"));
        Assert.That(factory, Does.Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", ManagerPayrollDbContext.Schema)"));
    }

    private static string Root()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "BreviERP.sln"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        return root!.FullName;
    }
}
