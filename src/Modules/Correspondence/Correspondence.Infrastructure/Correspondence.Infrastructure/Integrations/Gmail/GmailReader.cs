using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Infrastructure.Integrations.Gmail.Letters;
using Microsoft.Extensions.Options;

namespace Correspondence.Infrastructure.Integrations.Gmail;

/// <summary>
/// The Gmail API, reading only (MAIL-001 R-12–R-15). Every failure becomes an outcome with a Ukrainian reason that has
/// no token, address or content.
/// </summary>
internal sealed class GmailReader(HttpClient http, IOptions<GmailReadingOptions> options, GmailPace pace, TimeProvider time)
    : IGmailReader
{
    private const string MessagesUrl = "https://gmail.googleapis.com/gmail/v1/users/me/messages";
    private const int PageSize = 500;

    /// <summary>50,000 letters in one window: more means Gmail repeats a page.</summary>
    private const int MaxPages = 100;

    public async Task<GmailRead<string>> OpenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var token = await GoogleTokens.RequestAsync(http, options.Value, new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken
        }, cancellationToken);
        return token.IsOk ? GmailRead.Ok(token.Value!.AccessToken!) : GmailRead.Failed<string>(token.Outcome, token.Reason!);
    }

    public async Task<GmailRead<IReadOnlyList<string>>> ListIdsAsync(string accessToken, DateTimeOffset from,
        DateTimeOffset to, CancellationToken cancellationToken)
    {
        var query = Uri.EscapeDataString(
            $"after:{from.ToUnixTimeSeconds()} before:{to.ToUnixTimeSeconds() + 1} -in:drafts -in:chats");
        var ids = new List<string>();
        string? next = null;
        for (var page = 0; page < MaxPages; page++)
        {
            var url = $"{MessagesUrl}?maxResults={PageSize}&q={query}"
                      + (next is null ? string.Empty : $"&pageToken={Uri.EscapeDataString(next)}");
            var read = await GetAsync<GmailMessageList>(url, accessToken, cancellationToken);
            if (!read.IsOk) return GmailRead.Failed<IReadOnlyList<string>>(read.Outcome, read.Reason!);
            ids.AddRange((read.Value!.Messages ?? []).Select(x => x.Id).OfType<string>());
            next = read.Value.NextPageToken;
            if (string.IsNullOrEmpty(next)) return GmailRead.Ok<IReadOnlyList<string>>(ids);
        }

        return GmailRead.Failed<IReadOnlyList<string>>(GmailOutcome.Unavailable, "Gmail віддає нескінченний список листів.");
    }

    public async Task<GmailRead<LetterFacts>> GetLetterAsync(string accessToken, string gmailId,
        CancellationToken cancellationToken)
    {
        await pace.WaitAsync(options.Value.LettersPerMinute, cancellationToken);
        var read = await GetMessageAsync(accessToken, gmailId, cancellationToken);
        if (!read.IsOk) return GmailRead.Failed<LetterFacts>(read.Outcome, read.Reason!);
        try
        {
            return GmailRead.Ok(GmailLetterParser.Parse(read.Value!));
        }
        catch (FormatException exception)
        {
            return GmailRead.Failed<LetterFacts>(GmailOutcome.Unreadable, "Лист не розібрано: " + exception.Message);
        }
    }

    /// <summary>The letter is read again first: Gmail's attachment ids change, part numbers do not.</summary>
    public async Task<GmailRead<GmailFile>> GetFileAsync(string accessToken, string gmailId, string partId,
        CancellationToken cancellationToken)
    {
        var message = await GetMessageAsync(accessToken, gmailId, cancellationToken);
        if (!message.IsOk) return GmailRead.Failed<GmailFile>(message.Outcome, message.Reason!);
        var part = message.Value!.Payload?.All().FirstOrDefault(x => x.PartId == partId && x.IsFile);
        if (part is null) return GmailRead.Failed<GmailFile>(GmailOutcome.Missing, "Файла немає в листі.");

        var data = part.Body!.Data;
        if (part.Body.AttachmentId is { } attachmentId)
        {
            var body = await GetAsync<GmailBody>(
                $"{MessagesUrl}/{Uri.EscapeDataString(gmailId)}/attachments/{Uri.EscapeDataString(attachmentId)}",
                accessToken, cancellationToken);
            if (!body.IsOk) return GmailRead.Failed<GmailFile>(body.Outcome, body.Reason!);
            data = body.Value!.Data;
        }

        try
        {
            return GmailRead.Ok(new GmailFile(GmailLetterParser.FileName(part), LetterBody.Bytes(data)));
        }
        catch (FormatException)
        {
            return GmailRead.Failed<GmailFile>(GmailOutcome.Unavailable, "Gmail віддав пошкоджений файл.");
        }
    }

    private Task<GmailRead<GmailMessage>> GetMessageAsync(string accessToken, string gmailId,
        CancellationToken cancellationToken) =>
        GetAsync<GmailMessage>($"{MessagesUrl}/{Uri.EscapeDataString(gmailId)}?format=full", accessToken, cancellationToken);

    /// <summary>One repeat after a wait when Gmail is busy or failed for a moment.</summary>
    private async Task<GmailRead<T>> GetAsync<T>(string url, string accessToken, CancellationToken cancellationToken)
        where T : class
    {
        var (read, mayRepeat) = await SendAsync<T>(url, accessToken, cancellationToken);
        if (!mayRepeat) return read;
        await Task.Delay(TimeSpan.FromSeconds(options.Value.RetryWaitSeconds), time, cancellationToken);
        return (await SendAsync<T>(url, accessToken, cancellationToken)).Read;
    }

    private async Task<(GmailRead<T> Read, bool MayRepeat)> SendAsync<T>(string url, string accessToken,
        CancellationToken cancellationToken) where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode) return Refused<T>(response.StatusCode, body);
            return JsonSerializer.Deserialize<T>(body) is { } value
                ? (GmailRead.Ok(value), false)
                : (GmailRead.Failed<T>(GmailOutcome.Unreadable, "Порожня відповідь Gmail."), false);
        }
        catch (JsonException)
        {
            return (GmailRead.Failed<T>(GmailOutcome.Unreadable, "Незрозуміла відповідь Gmail."), false);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException
                                          && !cancellationToken.IsCancellationRequested)
        {
            return (GmailRead.Failed<T>(GmailOutcome.Unavailable, "Gmail не відповів."), true);
        }
    }

    private static (GmailRead<T>, bool) Refused<T>(HttpStatusCode status, string body)
    {
        bool Says(string reason) => body.Contains(reason, StringComparison.OrdinalIgnoreCase);
        return status switch
        {
            HttpStatusCode.NotFound => (GmailRead.Failed<T>(GmailOutcome.Missing, "Листа вже немає в Gmail."), false),
            HttpStatusCode.TooManyRequests => (Unavailable<T>("Gmail просить зачекати. Наступний запуск продовжить."), true),
            HttpStatusCode.Forbidden when Says("rateLimitExceeded") =>
                (Unavailable<T>("Gmail просить зачекати. Наступний запуск продовжить."), true),
            HttpStatusCode.Forbidden when Says("accessNotConfigured") || Says("SERVICE_DISABLED") =>
                (Unavailable<T>("Gmail API вимкнено в проєкті Google."), false),
            HttpStatusCode.Forbidden when Says("insufficientPermissions") || Says("SCOPE_INSUFFICIENT") =>
                (GmailRead.Failed<T>(GmailOutcome.AccessLost, GoogleTokens.AccessLost), false),
            _ => (Unavailable<T>($"Gmail недоступний: HTTP {(int)status}."), (int)status >= 500)
        };
    }

    private static GmailRead<T> Unavailable<T>(string reason) => GmailRead.Failed<T>(GmailOutcome.Unavailable, reason);
}
