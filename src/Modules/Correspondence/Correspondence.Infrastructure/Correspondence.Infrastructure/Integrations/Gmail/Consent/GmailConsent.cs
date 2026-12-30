using System.Text;
using System.Text.Json;
using Correspondence.Application.Abstractions.Gmail;
using Microsoft.Extensions.Options;

namespace Correspondence.Infrastructure.Integrations.Gmail.Consent;

/// <summary>Google's consent for reading only: <c>openid email gmail.readonly</c> (MAIL-001 R-11).</summary>
internal sealed class GmailConsent(HttpClient http, IOptions<GmailReadingOptions> options) : IGmailConsent
{
    private const string AuthorizeUrl = "https://accounts.google.com/o/oauth2/v2/auth";

    public bool IsConfigured => options.Value.IsConfigured;

    public Uri ConsentUrl(string state)
    {
        var query = new Dictionary<string, string>
        {
            ["client_id"] = options.Value.ClientId.Trim(),
            ["redirect_uri"] = options.Value.RedirectUri,
            ["response_type"] = "code",
            ["scope"] = $"openid email {GoogleTokens.ReadScope}",
            ["access_type"] = "offline",
            ["prompt"] = "consent select_account",
            ["state"] = state
        };
        return new Uri($"{AuthorizeUrl}?{string.Join('&', query.Select(x => $"{x.Key}={Uri.EscapeDataString(x.Value)}"))}");
    }

    public async Task<GmailRead<GmailGrant>> ExchangeCodeAsync(string code, CancellationToken cancellationToken)
    {
        var token = await GoogleTokens.RequestAsync(http, options.Value, new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = options.Value.RedirectUri
        }, cancellationToken);
        if (!token.IsOk) return GmailRead.Failed<GmailGrant>(token.Outcome, token.Reason!);
        if (token.Value!.Scope?.Split(' ').Contains(GoogleTokens.ReadScope) != true)
            return Refused("Не дозволено читання листів.");
        if (string.IsNullOrEmpty(token.Value.RefreshToken)) return Refused("Google не видав постійний доступ.");
        return VerifiedEmail(token.Value.IdToken) is { } email
            ? GmailRead.Ok(new GmailGrant(email, token.Value.RefreshToken))
            : Refused("Google не повідомив адресу пошти.");
    }

    public string ReturnUrl(string outcome, string? reason) =>
        $"{options.Value.ReturnPage}?gmail={outcome}" + (reason is null ? string.Empty : $"&reason={reason}");

    /// <summary>
    /// The address of the ID token. It came straight from Google over TLS, so its signature need not be checked (OpenID
    /// Connect Core 3.1.3.7).
    /// </summary>
    internal static string? VerifiedEmail(string? idToken)
    {
        if (idToken?.Split('.') is not { Length: 3 } parts) return null;
        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var json = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            var root = json.RootElement;
            var verified = root.TryGetProperty("email_verified", out var flag)
                           && (flag.ValueKind == JsonValueKind.True
                               || (flag.ValueKind == JsonValueKind.String && flag.GetString() == "true"));
            return verified && root.TryGetProperty("email", out var email) ? email.GetString() : null;
        }
        catch (Exception exception) when (exception is FormatException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static GmailRead<GmailGrant> Refused(string reason) =>
        GmailRead.Failed<GmailGrant>(GmailOutcome.AccessLost, reason);
}
