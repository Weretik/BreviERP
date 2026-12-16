using Ardalis.Result;
using BuildingBlocks.Application.Actors;
using BuildingBlocks.Domain.Identifiers.People;
using FluentValidation.TestHelper;
using Identity.Application.Abstractions.AccessTokens;
using Identity.Application.Features.AccessTokens.Commands.CreateAccessToken;
using Identity.Application.Features.AccessTokens.Commands.RevokeAccessToken;
using Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;
using Identity.Domain.AccessTokens;
using Microsoft.Extensions.Time.Testing;
using UnitTests.Platform.DomainEvents;

namespace UnitTests.Identity.AccessTokens;

/// <summary>Creating, revoking and listing own tokens (CLI-001 SC-01, SC-02, SC-08, SC-09, SC-11).</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class AccessTokenHandlerTests
{
    private const int Me = 7;
    private const int SomeoneElse = 8;

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero));
    private readonly FakeTokens _tokens = new();
    private readonly FakeCliAccess _cli = new();
    private FixedActor _actor = new(new Actor(Me, "me@brevi.com.ua", ["Admin"]));

    private CreateAccessTokenHandler Create() => new(_actor, _cli, new FakeGenerator(), _tokens, _time);

    [Test]
    public async Task Create_returns_the_plain_token_once_and_keeps_only_its_hash()
    {
        var result = await Create().Handle(new CreateAccessTokenCommand("Ноутбук", 7), CancellationToken.None);

        var saved = _tokens.Saved.Single();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Token, Is.EqualTo(FakeGenerator.Token));
            Assert.That(result.Value.Prefix, Is.EqualTo("abcdefgh"));
            Assert.That(result.Value.ExpiresAt, Is.EqualTo(_time.GetUtcNow().AddDays(7)));
            Assert.That(saved.Owner, Is.EqualTo(new UserId(Me)));
            Assert.That(saved.Hash.Value, Is.EqualTo(new string('c', AccessTokenHash.Length)));
            Assert.That(_tokens.SaveCalls, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Create_without_days_gives_thirty()
    {
        var result = await Create().Handle(new CreateAccessTokenCommand("Ноутбук", null), CancellationToken.None);

        Assert.That(result.Value.ExpiresAt, Is.EqualTo(_time.GetUtcNow().AddDays(30)));
    }

    [Test]
    public async Task Create_without_cli_access_is_forbidden_and_saves_nothing()
    {
        _cli.Allowed = false;

        var result = await Create().Handle(new CreateAccessTokenCommand("Ноутбук", 30), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Forbidden));
            Assert.That(_tokens.Saved, Is.Empty);
        });
    }

    [Test]
    public async Task Create_refuses_a_sixth_working_token()
    {
        for (var i = 0; i < AccessToken.MaxActivePerOwner; i++)
            await Create().Handle(new CreateAccessTokenCommand($"Токен {i}", 30), CancellationToken.None);

        var sixth = await Create().Handle(new CreateAccessTokenCommand("Зайвий", 30), CancellationToken.None);

        Assert.That(sixth.Status, Is.EqualTo(ResultStatus.Conflict));
    }

    [Test]
    public async Task Create_without_a_signed_in_person_is_unauthorized()
    {
        _actor = new FixedActor(null);

        var result = await Create().Handle(new CreateAccessTokenCommand("Ноутбук", 30), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Unauthorized));
    }

    [Test]
    public void Create_validator_checks_the_name_and_the_days()
    {
        var validator = new CreateAccessTokenValidator();

        validator.TestValidate(new CreateAccessTokenCommand("", 30)).ShouldHaveValidationErrorFor(x => x.Name);
        validator.TestValidate(new CreateAccessTokenCommand(new string('я', 61), 30))
            .ShouldHaveValidationErrorFor(x => x.Name);
        validator.TestValidate(new CreateAccessTokenCommand("Ноутбук", 45)).ShouldHaveValidationErrorFor(x => x.LifetimeDays);
        validator.TestValidate(new CreateAccessTokenCommand("Ноутбук", null)).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public async Task Revoke_stops_an_own_token_and_a_second_revoke_is_still_a_success()
    {
        var id = (await Create().Handle(new CreateAccessTokenCommand("Ноутбук", 30), CancellationToken.None)).Value.Id;
        var revoke = new RevokeAccessTokenHandler(_actor, _tokens, _time);

        var first = await revoke.Handle(new RevokeAccessTokenCommand(id), CancellationToken.None);
        var second = await revoke.Handle(new RevokeAccessTokenCommand(id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess && second.IsSuccess, Is.True);
            Assert.That(_tokens.Saved.Single().RevokedAt, Is.EqualTo(_time.GetUtcNow()));
        });
    }

    [Test]
    public async Task Revoke_of_someone_elses_token_answers_not_found()
    {
        var id = (await Create().Handle(new CreateAccessTokenCommand("Ноутбук", 30), CancellationToken.None)).Value.Id;
        var other = new FixedActor(new Actor(SomeoneElse, "other@brevi.com.ua", ["Admin"]));

        var result = await new RevokeAccessTokenHandler(other, _tokens, _time)
            .Handle(new RevokeAccessTokenCommand(id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(_tokens.Saved.Single().RevokedAt, Is.Null);
        });
    }

    [Test]
    public async Task List_reads_only_the_signed_in_persons_tokens()
    {
        var reads = new FakeReads();

        await new GetMyAccessTokensHandler(_actor, reads).Handle(new GetMyAccessTokensQuery(), CancellationToken.None);

        Assert.That(reads.AskedFor, Is.EqualTo(new UserId(Me)));
    }

    private sealed class FakeGenerator : IAccessTokenGenerator
    {
        public const string Token = "brv_abcdefgh-rest-of-the-random-token-value";

        public GeneratedAccessToken Generate() => new(Token,
            AccessTokenHash.From(new string('c', AccessTokenHash.Length)).Value, AccessTokenPrefix.From("abcdefgh").Value);
    }

    private sealed class FakeCliAccess : ICliAccess
    {
        public bool Allowed { get; set; } = true;

        public Task<bool> AllowsAsync(UserId person, CancellationToken cancellationToken) => Task.FromResult(Allowed);
    }

    private sealed class FakeTokens : IAccessTokenRepository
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

    private sealed class FakeReads : IAccessTokenReadRepository
    {
        public UserId? AskedFor { get; private set; }

        public Task<IReadOnlyList<AccessTokenListItem>> ListAsync(UserId owner, CancellationToken cancellationToken)
        {
            AskedFor = owner;
            return Task.FromResult<IReadOnlyList<AccessTokenListItem>>([]);
        }
    }
}
