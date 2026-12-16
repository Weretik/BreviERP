using BuildingBlocks.Domain.Identifiers.People;
using Identity.Application.Abstractions.AccessTokens;
using Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;
using Identity.Domain.AccessTokens;

namespace UnitTests.Identity.AccessTokens;

// In-memory ports of the access token handlers (CLI-001).
internal sealed class FakeGenerator : IAccessTokenGenerator
{
    public const string Token = "brv_abcdefgh-rest-of-the-random-token-value";

    public GeneratedAccessToken Generate() => new(Token,
        AccessTokenHash.From(new string('c', AccessTokenHash.Length)).Value, AccessTokenPrefix.From("abcdefgh").Value);
}

internal sealed class FakeCliAccess : ICliAccess
{
    public bool Allowed { get; set; } = true;

    public Task<bool> AllowsAsync(UserId person, CancellationToken cancellationToken) => Task.FromResult(Allowed);
}

internal sealed class FakeTokens : IAccessTokenRepository
{
    public List<AccessToken> Saved { get; } = [];
    public int SaveCalls { get; private set; }
    private readonly List<AccessToken> _pending = [];

    public Task<int> CountActiveAsync(UserId owner, DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.Count(x => x.Owner == owner && x.IsActiveAt(now)));

    public Task<AccessToken?> GetAsync(AccessTokenId id, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.SingleOrDefault(x => x.Id == id));

    public void Add(AccessToken token) => _pending.Add(token);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Saved.AddRange(_pending);
        _pending.Clear();
        SaveCalls++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeReads : IAccessTokenReadRepository
{
    public UserId? AskedFor { get; private set; }

    public Task<IReadOnlyList<AccessTokenListItem>> ListAsync(UserId owner, CancellationToken cancellationToken)
    {
        AskedFor = owner;
        return Task.FromResult<IReadOnlyList<AccessTokenListItem>>([]);
    }
}
