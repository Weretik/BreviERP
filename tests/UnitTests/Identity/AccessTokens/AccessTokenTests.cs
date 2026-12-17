using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Identity.Domain.AccessTokens;

namespace UnitTests.Identity.AccessTokens;

/// <summary>The rules of a personal access token itself (CLI-001 D4, D5; SC-01, SC-09, SC-11).</summary>
public sealed class AccessTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly UserId Owner = new(7);
    private static readonly AccessTokenHash Hash = AccessTokenHash.From(new string('a', AccessTokenHash.Length)).Value;
    private static readonly AccessTokenPrefix Prefix = AccessTokenPrefix.From("k3J9_x-Q").Value;

    private static DomainResult<AccessToken> Create(string? name = "Ноутбук", int days = 30, int activeTokens = 0) =>
        AccessToken.Create(Owner, name, Hash, Prefix, AccessTokenLifetime.FromDays(days).Value, activeTokens, Now);

    [Test]
    public void Create_keeps_the_owner_the_trimmed_name_and_the_expiry()
    {
        var token = Create("  Ноутбук  ", days: 30).Value;

        Assert.Multiple(() =>
        {
            Assert.That(token.Owner, Is.EqualTo(Owner));
            Assert.That(token.Name, Is.EqualTo("Ноутбук"));
            Assert.That(token.Hash, Is.EqualTo(Hash));
            Assert.That(token.Prefix, Is.EqualTo(Prefix));
            Assert.That(token.CreatedAt, Is.EqualTo(Now));
            Assert.That(token.ExpiresAt, Is.EqualTo(Now.AddDays(30)));
            Assert.That(token.RevokedAt, Is.Null);
            Assert.That(token.LastUsedAt, Is.Null);
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Create_refuses_an_empty_name(string? name) =>
        Assert.That(Create(name).Error, Is.EqualTo(AccessTokenErrors.NameRequired));

    [Test]
    public void Create_refuses_a_name_longer_than_the_limit() =>
        Assert.That(Create(new string('я', AccessToken.NameMaxLength + 1)).Error, Is.EqualTo(AccessTokenErrors.NameTooLong));

    [Test]
    public void Create_refuses_a_sixth_working_token()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Create(activeTokens: AccessToken.MaxActivePerOwner - 1).IsSuccess, Is.True);
            Assert.That(Create(activeTokens: AccessToken.MaxActivePerOwner).Error, Is.EqualTo(AccessTokenErrors.TooMany));
        });
    }

    [TestCase(7)]
    [TestCase(30)]
    [TestCase(90)]
    public void Lifetime_accepts_the_offered_days(int days) =>
        Assert.That(AccessTokenLifetime.FromDays(days).Value.Days, Is.EqualTo(days));

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(45)]
    [TestCase(91)]
    [TestCase(365)]
    public void Lifetime_refuses_any_other_number_of_days(int days) =>
        Assert.That(AccessTokenLifetime.FromDays(days).Error, Is.EqualTo(AccessTokenErrors.LifetimeInvalid));

    [Test]
    public void Lifetime_defaults_to_thirty_days() => Assert.That(AccessTokenLifetime.Default.Days, Is.EqualTo(30));

    [Test]
    public void A_token_works_until_it_expires()
    {
        var token = Create(days: 7).Value;

        Assert.Multiple(() =>
        {
            Assert.That(token.IsActiveAt(Now), Is.True);
            Assert.That(token.IsActiveAt(Now.AddDays(7).AddTicks(-1)), Is.True);
            Assert.That(token.IsActiveAt(Now.AddDays(7)), Is.False);
        });
    }

    [Test]
    public void A_revoked_token_stops_and_a_second_revoke_keeps_the_first_time()
    {
        var token = Create().Value;

        token.Revoke(Now.AddHours(1));
        token.Revoke(Now.AddHours(2));

        Assert.Multiple(() =>
        {
            Assert.That(token.IsActiveAt(Now.AddHours(1)), Is.False);
            Assert.That(token.RevokedAt, Is.EqualTo(Now.AddHours(1)));
        });
    }

    [TestCase(null)]
    [TestCase("abc")]
    [TestCase("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [TestCase("gggggggggggggggggggggggggggggggggggggggggggggggggggggggggggggggg")]
    public void Hash_must_be_64_lowercase_hex_characters(string? hex) =>
        Assert.That(AccessTokenHash.From(hex).Error, Is.EqualTo(AccessTokenErrors.HashInvalid));

    [TestCase(null)]
    [TestCase("short")]
    [TestCase("k3J9+x/Q")]
    public void Prefix_must_be_8_url_safe_characters(string? value) =>
        Assert.That(AccessTokenPrefix.From(value).Error, Is.EqualTo(AccessTokenErrors.PrefixInvalid));
}
