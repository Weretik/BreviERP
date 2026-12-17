using Ardalis.Result;
using BuildingBlocks.Application.Actors;
using BuildingBlocks.Domain.Identifiers.People;
using FluentValidation.TestHelper;
using Identity.Application.Features.AccessTokens.Commands.CreateAccessToken;
using Identity.Application.Features.AccessTokens.Commands.RevokeStaffAccessToken;
using Identity.Application.Features.AccessTokens.Queries.GetStaffAccessTokens;
using Identity.Application.Features.Users.Commands.SetStaffCliAccess;
using Microsoft.Extensions.Time.Testing;
using UnitTests.Platform.DomainEvents;

namespace UnitTests.Identity.AccessTokens;

/// <summary>The director's list and revoke of another person's tokens (CLI-001 D3, D7).</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class StaffAccessTokenHandlerTests
{
    private const int Owner = 7;

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero));
    private readonly FakeTokens _tokens = new();
    private readonly FixedActor _director = new(new Actor(1, "director@brevi.com.ua", ["Director", "Admin"]));
    private readonly FixedActor _admin = new(new Actor(2, "admin@brevi.com.ua", ["Admin"]));

    [Test]
    public async Task The_director_revokes_a_persons_token_and_a_second_revoke_is_still_a_success()
    {
        var id = await IssueAsync();
        var revoke = new RevokeStaffAccessTokenHandler(_director, _tokens, _time);

        var first = await revoke.Handle(new RevokeStaffAccessTokenCommand(Owner, id), CancellationToken.None);
        var second = await revoke.Handle(new RevokeStaffAccessTokenCommand(Owner, id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess && second.IsSuccess, Is.True);
            Assert.That(_tokens.Saved.Single().RevokedAt, Is.EqualTo(_time.GetUtcNow()));
        });
    }

    [Test]
    public async Task Anybody_but_the_director_is_forbidden()
    {
        var id = await IssueAsync();

        var revoke = await new RevokeStaffAccessTokenHandler(_admin, _tokens, _time)
            .Handle(new RevokeStaffAccessTokenCommand(Owner, id), CancellationToken.None);
        var list = await new GetStaffAccessTokensHandler(_admin, new FakeReads())
            .Handle(new GetStaffAccessTokensQuery(Owner), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(revoke.Status, Is.EqualTo(ResultStatus.Forbidden));
            Assert.That(list.Status, Is.EqualTo(ResultStatus.Forbidden));
            Assert.That(_tokens.Saved.Single().RevokedAt, Is.Null);
        });
    }

    [Test]
    public async Task A_token_of_another_person_than_the_one_named_answers_not_found()
    {
        var id = await IssueAsync();

        var result = await new RevokeStaffAccessTokenHandler(_director, _tokens, _time)
            .Handle(new RevokeStaffAccessTokenCommand(Owner + 1, id), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public async Task The_director_lists_the_named_persons_tokens()
    {
        var reads = new FakeReads();

        await new GetStaffAccessTokensHandler(_director, reads).Handle(new GetStaffAccessTokensQuery(Owner), CancellationToken.None);

        Assert.That(reads.AskedFor, Is.EqualTo(new UserId(Owner)));
    }

    [Test]
    public void Validators_need_a_person_and_a_token()
    {
        new RevokeStaffAccessTokenValidator().TestValidate(new RevokeStaffAccessTokenCommand(0, Guid.Empty))
            .ShouldHaveValidationErrorFor(x => x.UserId);
        new RevokeStaffAccessTokenValidator().TestValidate(new RevokeStaffAccessTokenCommand(0, Guid.Empty))
            .ShouldHaveValidationErrorFor(x => x.TokenId);
        new GetStaffAccessTokensValidator().TestValidate(new GetStaffAccessTokensQuery(0))
            .ShouldHaveValidationErrorFor(x => x.UserId);
        new SetStaffCliAccessValidator().TestValidate(new SetStaffCliAccessCommand(0, true))
            .ShouldHaveValidationErrorFor(x => x.UserId);
    }

    private async Task<Guid> IssueAsync()
    {
        var owner = new FixedActor(new Actor(Owner, "owner@brevi.com.ua", ["Admin"]));
        var created = await new CreateAccessTokenHandler(owner, new FakeCliAccess(), new FakeGenerator(), _tokens, _time)
            .Handle(new CreateAccessTokenCommand("Ноутбук", 30), CancellationToken.None);
        return created.Value.Id;
    }
}
