using System.Net.Http.Headers;
using System.Net.Http.Json;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Options;
using Scheduling.Application.Abstractions;

namespace Scheduling.Infrastructure.Integrations.CloudRun;

/// <summary>
/// Starts one execution of the tasks job through the Cloud Run Admin API (<c>jobs:run</c>) with the argument
/// <c>--tasks=key:runId,...</c>. The API's own service account needs <c>roles/run.jobsExecutorWithOverrides</c> on
/// that job (SCH-001 EN-01).
/// </summary>
internal sealed class CloudRunTaskJobLauncher(HttpClient http, IOptions<CloudRunJobOptions> options) : ITaskJobLauncher
{
    private const string Scope = "https://www.googleapis.com/auth/cloud-platform";

    public static string Argument(IEnumerable<TaskLaunch> launches) =>
        "--tasks=" + string.Join(',', launches.Select(x => $"{x.Key}:{x.RunId}"));

    public async Task<string?> LaunchAsync(IReadOnlyList<TaskLaunch> launches, CancellationToken cancellationToken)
    {
        var job = options.Value;
        if (!job.IsConfigured) return "запуск задач у Google Cloud не налаштований (Scheduler:Job).";

        var token = await AccessTokenAsync(cancellationToken);
        var url = $"https://run.googleapis.com/v2/projects/{job.Project}/locations/{job.Region}/jobs/{job.Name}:run";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(new { overrides = new { containerOverrides = new[] { new { args = new[] { Argument(launches) } } } } })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode) return null;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return $"Cloud Run відповів {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}";
    }

    /// <summary>
    /// The token of the Cloud Run runtime account, asked straight from the metadata server. Application Default
    /// Credentials look for that server once per process and keep a failed look for good, so one slow start of an
    /// instance would fail every launch until it is replaced; ADC stay as the fallback for a developer machine.
    /// </summary>
    private static async Task<string> AccessTokenAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await new ComputeCredential().GetAccessTokenForRequestAsync(cancellationToken: cancellationToken);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            var credential = (await GoogleCredential.GetApplicationDefaultAsync(cancellationToken)).CreateScoped(Scope);
            return await ((ITokenAccess)credential).GetAccessTokenForRequestAsync(cancellationToken: cancellationToken);
        }
    }
}
