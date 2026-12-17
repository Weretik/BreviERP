namespace Identity.Domain.AccessTokens;

/// <summary>Identity of <see cref="AccessToken"/>; a version 7 GUID made by the code (CLI-001).</summary>
public readonly record struct AccessTokenId(Guid Value)
{
    public static AccessTokenId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
