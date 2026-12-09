namespace Production.Application.Features.Files.Shared;

/// <summary>The bytes of a task file for the viewer, with its type and name.</summary>
public sealed record ProductionFileContent(byte[] Content, string ContentType, string Name);
