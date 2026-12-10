namespace ArchitectureTests.Modules.AiAdapters;

/// <summary>
/// Calling a model is an outbound adapter (we call an AI provider), so the client and its packages live in
/// Infrastructure (or a shared <c>BuildingBlocks.Integrations.&lt;Provider&gt;</c> project) behind a port that Application
/// declares, like any other external system (ADR-0024). Today the <c>Ai</c> module calls OpenAI from its Infrastructure.
/// </summary>
public sealed class ModelClientTests
{
    private static readonly string[] ModelPackagePrefixes =
    [
        "Microsoft.Extensions.AI",
        "Microsoft.Agents.AI",
        "Microsoft.SemanticKernel",
        "OpenAI",
        "Azure.AI.OpenAI",
        "Anthropic",
        "Google.GenAI",
    ];

    [Test]
    public void Model_client_packages_are_referenced_only_by_infrastructure_and_integration_projects()
    {
        var offending = McpAdapterTests.SourceProjects()
            .Where(project => !project.Name.EndsWith(".Infrastructure", StringComparison.Ordinal) &&
                              !project.Name.StartsWith("BuildingBlocks.Integrations.", StringComparison.Ordinal))
            .SelectMany(project => project.Packages
                .Where(package => ModelPackagePrefixes.Any(prefix => package.StartsWith(prefix, StringComparison.Ordinal)))
                .Select(package => $"{project.Name} -> {package}"))
            .ToArray();

        Assert.That(offending, Is.Empty);
    }
}
