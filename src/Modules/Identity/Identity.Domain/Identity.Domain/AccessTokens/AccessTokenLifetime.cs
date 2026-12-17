namespace Identity.Domain.AccessTokens;

/// <summary>How long a token lives (CLI-001 D5): 7, 30 or 90 days, nothing else; 30 when the person does not choose.</summary>
public readonly record struct AccessTokenLifetime
{
    public static readonly IReadOnlyList<int> AllowedDays = [7, 30, 90];

    public static AccessTokenLifetime Default { get; } = new(30);

    private AccessTokenLifetime(int days) => Days = days;

    public int Days { get; }

    public static DomainResult<AccessTokenLifetime> FromDays(int days) =>
        AllowedDays.Contains(days) ? new AccessTokenLifetime(days) : AccessTokenErrors.LifetimeInvalid;

    /// <summary>The moment a token made at <paramref name="createdAt"/> stops working.</summary>
    public DateTimeOffset ExpiryFrom(DateTimeOffset createdAt) => createdAt.AddDays(Days);
}
