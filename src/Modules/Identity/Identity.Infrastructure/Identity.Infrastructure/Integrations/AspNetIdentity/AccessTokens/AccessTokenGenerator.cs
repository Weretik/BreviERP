using System.Buffers.Text;
using System.Security.Cryptography;
using Identity.Application.Abstractions.AccessTokens;

namespace Identity.Infrastructure.Integrations.AspNetIdentity.AccessTokens;

/// <summary>
/// Makes tokens from the operating system's cryptographic random source, never <see cref="Random"/>, whose next value
/// can be guessed from earlier ones.
/// </summary>
internal sealed class AccessTokenGenerator : IAccessTokenGenerator
{
    public GeneratedAccessToken Generate()
    {
        var token = AccessTokenFormat.Marker + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(AccessTokenFormat.RandomBytes));
        return new GeneratedAccessToken(token, AccessTokenFormat.HashOf(token), AccessTokenFormat.PrefixOf(token));
    }
}
