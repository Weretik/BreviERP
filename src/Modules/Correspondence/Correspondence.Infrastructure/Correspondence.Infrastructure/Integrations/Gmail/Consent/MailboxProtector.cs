using System.Security.Cryptography;
using System.Text.Json;
using Correspondence.Application.Abstractions.Gmail;
using Microsoft.AspNetCore.DataProtection;

namespace Correspondence.Infrastructure.Integrations.Gmail.Consent;

/// <summary>
/// ASP.NET Data Protection with keys in PostgreSQL, so the API that saves a token and the background job that reads with
/// it share them.
/// </summary>
internal sealed class MailboxProtector(IDataProtectionProvider provider) : IMailboxProtector
{
    private readonly IDataProtector _tokens = provider.CreateProtector("Correspondence.Mailbox.RefreshToken.v1");
    private readonly ITimeLimitedDataProtector _states =
        provider.CreateProtector("Correspondence.Mailbox.ConsentState.v1").ToTimeLimitedDataProtector();

    public string ProtectToken(string refreshToken) => _tokens.Protect(refreshToken);

    public string? UnprotectToken(string protectedToken)
    {
        try
        {
            return _tokens.Unprotect(protectedToken);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    public string ProtectState(ConsentState state, TimeSpan lifetime) =>
        _states.Protect(JsonSerializer.Serialize(state), lifetime);

    public ConsentState? UnprotectState(string? state)
    {
        if (string.IsNullOrEmpty(state)) return null;
        try
        {
            return JsonSerializer.Deserialize<ConsentState>(_states.Unprotect(state));
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException or FormatException)
        {
            return null;
        }
    }
}
