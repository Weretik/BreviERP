namespace Identity.Domain.AccessTokens.Events;

/// <summary>What happened to a token, for «Журнал дій» (CLI-001 D9).</summary>
public enum AccessTokenAction
{
    Created,
    Revoked,
}
