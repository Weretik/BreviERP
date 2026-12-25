using System.Net;
using System.Text.Json;
using BuildingBlocks.Api.Errors;
using Identity.Api.Endpoints.CookieAuth.Shared;
using Identity.Api.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HostApiTests.Access;

/// <summary>The CSRF check of cookie sessions: which requests it stops, and the Problem Details it answers.</summary>
public sealed class CookieCsrfMiddlewareTests
{
    private const string SessionCookie = "__Host-brevi.session";
    private const string StaleSession = $"{SessionCookie}=session; brevi.csrf=token";

    [TestCase("application/json")]
    [TestCase("text/html")]
    public async Task Session_without_the_csrf_header_is_a_400_problem_in_Ukrainian(string accept)
    {
        using var request = Post("/api/orders", StaleSession);
        request.Headers.Add("Accept", accept);

        using var response = await SendAsync(request);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(json.RootElement.GetProperty("status").GetInt32(), Is.EqualTo(400));
            Assert.That(json.RootElement.GetProperty("code").GetString(), Is.EqualTo(ProblemCodes.InvalidCsrfToken));
            Assert.That(json.RootElement.GetProperty("detail").GetString(), Is.EqualTo("Сесія застаріла, оновіть сторінку."));
        });
    }

    [Test]
    public async Task Matching_header_passes()
    {
        using var request = Post("/api/orders", StaleSession);
        request.Headers.Add("X-CSRF-Token", "token");
        Assert.That((await SendAsync(request)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [Test]
    public async Task Sign_in_and_token_requests_are_not_checked()
    {
        using var signIn = Post("/api/auth/cookie/login", StaleSession);
        using var token = Post("/api/orders", cookies: null);
        token.Headers.Add("Authorization", "Bearer token");

        Assert.That((await SendAsync(signIn)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await SendAsync(token)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    private static HttpRequestMessage Post(string path, string? cookies)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (cookies is not null) request.Headers.Add("Cookie", cookies);
        return request;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        using var host = new HostBuilder()
            .ConfigureWebHost(web => web.UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddApiProblemDetails();
                    services.AddOptions<SessionCookieOptions>();
                    services.AddSingleton<SessionCookieWriter>();
                })
                .Configure(app =>
                {
                    app.UseMiddleware<CookieCsrfMiddleware>(SessionCookie);
                    app.Run(context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status204NoContent;
                        return Task.CompletedTask;
                    });
                }))
            .Build();
        await host.StartAsync();
        return await host.GetTestClient().SendAsync(request);
    }
}
