namespace BuildingBlocks.Application.Actors;

/// <summary>
/// The signed-in person a change is made by: account id, login (e-mail or user name) and role names.
/// <paramref name="ViaAgent"/> is true when the request came with a personal access token, that is from the admin CLI
/// an agent drives (CLI-001 D9): «Журнал дій» shows such a change as the person's agent.
/// </summary>
public sealed record Actor(int UserId, string Login, IReadOnlyList<string> Roles, bool ViaAgent = false);
