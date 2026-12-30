using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Correspondence.Application.Abstractions.Gmail;

namespace Correspondence.Infrastructure.Integrations.Gmail;

/// <summary>Google's token endpoint. Tokens and answers are never logged.</summary>
internal static class GoogleTokens
{
    public const string ReadScope = "https://www.googleapis.com/auth/gmail.readonly";
    public const string AccessLost = "Google більше не дає доступу до пошти. Підключіть її ще раз.";
    private const string TokenUrl = "https://oauth2.googleapis.com/token";

    public static async Task<GmailRead<TokenResponse>> RequestAsync(HttpClient http, GmailReadingOptions options,
        Dictionary<string, string> form, CancellationToken cancellationToken)
    {
        form["client_id"] = options.ClientId.Trim();
        form["client_secret"] = options.ClientSecret.Trim();
        try
        {
            using var response = await http.PostAsync(TokenUrl, new FormUrlEncodedContent(form), cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (response.IsSuccessStatusCode)
                return JsonSerializer.Deserialize<TokenResponse>(body) is { AccessToken.Length: > 0 } token
                    ? GmailRead.Ok(token)
                    : Unavailable("Google не видав доступ.");
            return ErrorCode(response.StatusCode, body) switch
            {
                "invalid_grant" => GmailRead.Failed<TokenResponse>(GmailOutcome.AccessLost, AccessLost),
                "invalid_client" or "unauthorized_client" => Unavailable("Google не прийняв ключ або секрет додатка."),
                _ => Unavailable($"Google не видав доступ: HTTP {(int)response.StatusCode}.")
            };
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException
                                          && !cancellationToken.IsCancellationRequested)
        {
            return Unavailable("Google не відповів.");
        }
    }

    private static string? ErrorCode(HttpStatusCode status, string body)
    {
        if (status is not (HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)) return null;
        return JsonSerializer.Deserialize<TokenError>(body)?.Error;
    }

    private static GmailRead<TokenResponse> Unavailable(string reason) =>
        GmailRead.Failed<TokenResponse>(GmailOutcome.Unavailable, reason);

    private sealed record TokenError([property: JsonPropertyName("error")] string? Error);
}

internal sealed record TokenResponse(
    [property: JsonPropertyName("access_token")] string? AccessToken,
    [property: JsonPropertyName("refresh_token")] string? RefreshToken,
    [property: JsonPropertyName("scope")] string? Scope,
    [property: JsonPropertyName("id_token")] string? IdToken);
