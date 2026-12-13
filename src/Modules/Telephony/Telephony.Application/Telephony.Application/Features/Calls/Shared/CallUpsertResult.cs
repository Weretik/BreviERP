namespace Telephony.Application.Features.Calls.Shared;

/// <summary>What an upsert of calls did; <paramref name="Skipped"/> holds the reasons of calls that broke a rule.</summary>
public sealed record CallUpsertResult(int Added, int Updated, int Unchanged, IReadOnlyList<string> Skipped);
