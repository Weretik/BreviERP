using System.Security.Cryptography;
using System.Text;
using Identity.Infrastructure.Integrations.AspNetIdentity.AccessTokens;

namespace UnitTests.Identity.AccessTokens;

/// <summary>The shape of a token and how it is made (CLI-001 D1, D4).</summary>
public sealed class AccessTokenFormatTests
{
    private readonly AccessTokenGenerator _generator = new();

    [Test]
    public void A_new_token_is_brv_and_43_url_safe_characters()
    {
        var token = _generator.Generate().Token;

        Assert.Multiple(() =>
        {
            Assert.That(token, Does.StartWith("brv_"));
            Assert.That(token, Has.Length.EqualTo(47));
            Assert.That(AccessTokenFormat.IsWellFormed(token), Is.True);
        });
    }

    [Test]
    public void The_kept_hash_is_the_sha256_of_the_token_and_the_prefix_its_first_characters()
    {
        var generated = _generator.Generate();
        var expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(generated.Token)));

        Assert.Multiple(() =>
        {
            Assert.That(generated.Hash.Value, Is.EqualTo(expected));
            Assert.That(generated.Prefix.Value, Is.EqualTo(generated.Token.Substring(4, 8)));
            Assert.That(AccessTokenFormat.HashOf(generated.Token), Is.EqualTo(generated.Hash));
        });
    }

    [Test]
    public void Two_tokens_are_never_the_same()
    {
        var tokens = Enumerable.Range(0, 1000).Select(_ => _generator.Generate().Token).ToHashSet();

        Assert.That(tokens, Has.Count.EqualTo(1000));
    }

    [TestCase("")]
    [TestCase("brv_short")]
    [TestCase("ghp_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [TestCase("brv_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA+")]
    [TestCase("brv_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Anything_else_is_not_a_token(string value) =>
        Assert.That(AccessTokenFormat.IsWellFormed(value), Is.False);
}
