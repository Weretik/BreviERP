using ActivityLog.Contracts.Activity;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Identity.Application.Features.Activity.EventHandlers;
using Identity.Domain.AccessTokens;
using Identity.Domain.AccessTokens.Events;
using Identity.Infrastructure.Persistence.Configurations.Users;

namespace UnitTests.Identity.AccessTokens;

/// <summary>Tokens and the CLI switch read as «Журнал дій» entries, never with the token itself (CLI-001 D9).</summary>
public sealed class AccessTokenActivityTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
    private static readonly AccessTokenHash Hash = AccessTokenHash.From(new string('a', AccessTokenHash.Length)).Value;
    private static readonly AccessTokenPrefix Prefix = AccessTokenPrefix.From("k3J9_x-Q").Value;

    private static AccessToken Create() => AccessToken.Create(new UserId(7), "Ноутбук", Hash, Prefix,
        AccessTokenLifetime.FromDays(30).Value, 0, Now).Value;

    private static IReadOnlyCollection<IDomainEvent> Events(IHasDomainEvents source) => source.DomainEvents;

    [Test]
    public void A_new_token_is_listed_with_its_name_and_lifetime_but_not_its_hash_or_prefix()
    {
        var token = Create();

        var entry = new AccessTokenActivity().Describe(Events(token).Single())!;

        Assert.Multiple(() =>
        {
            Assert.That(entry.Action, Is.EqualTo(ActivityActions.Created));
            Assert.That(entry.SubjectType, Is.EqualTo(AccessTokenActivity.TokenSubject));
            Assert.That(entry.SubjectId, Is.EqualTo(token.Id.ToString()));
            Assert.That(entry.SubjectTitle, Is.EqualTo("Ноутбук"));
            Assert.That(entry.Summary, Is.EqualTo("Строк дії 30 днів"));
            Assert.That(entry.SourceModule, Is.EqualTo("Identity"));
            Assert.That($"{entry.SubjectTitle} {entry.Summary}", Does.Not.Contain(Hash.Value).And.Not.Contain(Prefix.Value));
        });
    }

    [Test]
    public void Revoking_is_listed_once_and_a_repeat_raises_nothing()
    {
        var token = Create();
        ((IHasDomainEvents)token).ClearDomainEvents();

        token.Revoke(Now.AddHours(1));
        var revoked = Events(token).Single();
        ((IHasDomainEvents)token).ClearDomainEvents();
        token.Revoke(Now.AddHours(2));

        Assert.That(new AccessTokenActivity().Describe(revoked)!.Action, Is.EqualTo(ActivityActions.Cancelled));
        Assert.That(Events(token), Is.Empty);
    }

    [Test]
    public void Switching_cli_access_lists_the_person_and_the_field_and_a_repeat_raises_nothing()
    {
        var user = new AppUser { Id = 12, FullName = "Олена Коваль" };

        user.SetCliAccess(true);
        var turnedOn = Events(user).Single();
        ((IHasDomainEvents)user).ClearDomainEvents();
        user.SetCliAccess(true);

        var entry = new AccessTokenActivity().Describe(turnedOn)!;
        var change = entry.Changes.Single();
        Assert.Multiple(() =>
        {
            Assert.That(user.CliAccessAllowed, Is.True);
            Assert.That(Events(user), Is.Empty);
            Assert.That(entry.Action, Is.EqualTo(ActivityActions.Changed));
            Assert.That(entry.SubjectType, Is.EqualTo(AccessTokenActivity.CliAccessSubject));
            Assert.That((entry.SubjectId, entry.SubjectTitle), Is.EqualTo(("12", "Олена Коваль")));
            Assert.That((change.Field, change.From, change.To), Is.EqualTo(("Доступ через CLI", "вимкнено", "увімкнено")));
        });
    }

    [Test]
    public void Another_module_event_is_not_described() =>
        Assert.That(new AccessTokenActivity().Describe(new object()), Is.Null);
}
