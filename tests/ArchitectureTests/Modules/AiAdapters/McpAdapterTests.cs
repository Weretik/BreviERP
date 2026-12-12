using System.Xml.Linq;
namespace ArchitectureTests.Modules.AiAdapters;

/// <summary>
/// An MCP server is an inbound adapter (an AI client calls us), so a module's tools live in its optional sixth project,
/// <c>&lt;Module&gt;.Mcp</c>, never in the host, Infrastructure or another module (ADR-0024). The rules hold while no
/// module has tools yet, so the first <c>Mcp</c> project already lands inside them.
/// </summary>
public sealed class McpAdapterTests
{
    [Test]
    public void Mcp_projects_reference_only_their_own_application_and_contracts_other_contracts_and_building_blocks_api()
    {
        var offending = SourceProjects()
            .Where(project => IsMcp(project.Name))
            .SelectMany(project => project.References
                .Where(reference => reference != $"{ModuleOf(project.Name)}.Application" &&
                                    !reference.EndsWith(".Contracts", StringComparison.Ordinal) &&
                                    reference != "BuildingBlocks.Api")
                .Select(reference => $"{project.Name} -> {reference}"))
            .ToArray();

        Assert.That(offending, Is.Empty);
    }

    [Test]
    public void Mcp_project_is_referenced_only_by_its_own_module_api_for_registration()
    {
        var offending = SourceProjects()
            .SelectMany(project => project.References
                .Where(IsMcp)
                .Where(reference => project.Name != $"{ModuleOf(reference)}.Api")
                .Select(reference => $"{project.Name} -> {reference}"))
            .ToArray();

        Assert.That(offending, Is.Empty);
    }

    [Test]
    public void Mcp_sdk_is_referenced_only_by_mcp_projects_and_building_blocks_api()
    {
        var offending = SourceProjects()
            .Where(project => project.Packages.Any(package => package.StartsWith("ModelContextProtocol", StringComparison.Ordinal)))
            .Where(project => !IsMcp(project.Name) && project.Name != "BuildingBlocks.Api")
            .Select(project => project.Name)
            .ToArray();

        Assert.That(offending, Is.Empty);
    }

    internal static IReadOnlyList<(string Name, string[] References, string[] Packages)> SourceProjects()
        => Directory.GetFiles(Path.Combine(Root(), "src"), "*.csproj", SearchOption.AllDirectories)
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(segment => segment is "bin" or "obj"))
            .Select(path =>
            {
                var document = XDocument.Load(path);
                var references = document.Descendants("ProjectReference")
                    .Select(x => Path.GetFileNameWithoutExtension(x.Attribute("Include")!.Value.Replace('\\', '/')))
                    .ToArray();
                var packages = document.Descendants("PackageReference")
                    .Select(x => x.Attribute("Include")?.Value)
                    .OfType<string>()
                    .ToArray();
                return (Path.GetFileNameWithoutExtension(path), references, packages);
            })
            .ToArray();

    private static bool IsMcp(string name) => name.EndsWith(".Mcp", StringComparison.Ordinal);

    private static string ModuleOf(string projectName) => projectName[..projectName.LastIndexOf('.')];

    private static string Root()
    {
        var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "BreviERP.sln"))) root = root.Parent;
        Assert.That(root, Is.Not.Null);
        return root!.FullName;
    }
}
