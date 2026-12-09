using System.Xml.Linq;
namespace ArchitectureTests.Modules.Office;

/// <summary>«Контрагенти» (CP-001, ADR-0023): clients and suppliers use the other modules only through their Contracts.</summary>
public sealed class CounterpartiesDependencyTests
{
    private static readonly string[] OtherModules =
        ["Accounting", "Ai", "Catalog", "Content", "Crm", "Deals", "Identity", "Media", "Production", "Purchasing", "Reference", "Reminders", "Scheduling", "Warehouse"];

    [Test]
    public void Counterparties_layers_reference_no_other_module_internals_or_upper_layers()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "src", "Modules", "Counterparties"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        foreach (var layer in new[] { "Contracts", "Domain", "Application", "Infrastructure", "Api" })
        {
            var project = Path.Combine(root!.FullName, "src", "Modules", "Counterparties", $"Counterparties.{layer}",
                $"Counterparties.{layer}", $"Counterparties.{layer}.csproj");
            var references = XDocument.Load(project).Descendants("ProjectReference").Select(x => x.Attribute("Include")!.Value).ToArray();
            Assert.That(references.Where(x => !x.EndsWith(".Contracts.csproj"))
                .Any(x => OtherModules.Any(module => x.Contains($"{module}.", StringComparison.Ordinal))), Is.False, layer);
            if (layer == "Contracts") Assert.That(references, Is.Empty);
            if (layer == "Domain") Assert.That(references.All(x => x.Contains("BuildingBlocks.Domain")), Is.True);
            if (layer == "Application")
                Assert.That(references.Any(x => x.Contains("Infrastructure") || x.Contains("Counterparties.Api")), Is.False);
        }
    }

    [Test]
    public void Crm_and_Reference_no_longer_hold_clients_or_suppliers()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "src", "Modules", "Counterparties"))) root = root.Parent;
        var modules = Path.Combine(root!.FullName, "src", "Modules");
        Assert.Multiple(() =>
        {
            Assert.That(Directory.Exists(Path.Combine(modules, "Crm", "Crm.Domain", "Crm.Domain", "Customers")), Is.False);
            Assert.That(Directory.Exists(Path.Combine(modules, "Reference", "Reference.Domain", "Reference.Domain", "Suppliers")), Is.False);
            Assert.That(Directory.Exists(Path.Combine(modules, "Crm", "Crm.Contracts", "Crm.Contracts", "Customers")), Is.False);
            Assert.That(Directory.Exists(Path.Combine(modules, "Reference", "Reference.Contracts", "Reference.Contracts", "Suppliers")), Is.False);
        });
    }
}
