namespace Identity.Application.Abstractions.AccessTokens;

/// <summary>Makes a new random token, its hash and its prefix (CLI-001 D1, D4); Infrastructure uses a crypto RNG.</summary>
public interface IAccessTokenGenerator
{
    GeneratedAccessToken Generate();
}
