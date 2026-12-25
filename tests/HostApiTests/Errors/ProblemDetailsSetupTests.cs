using System.Text.Json;
using BuildingBlocks.Api.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HostApiTests.Errors;

/// <summary>An empty error answer (401, 403, an unknown address, a rate limit) gets a body with code and traceId.</summary>
public sealed class ProblemDetailsSetupTests
{
    [TestCase(400, "invalid_request")]
    [TestCase(401, "unauthorized")]
    [TestCase(403, "forbidden")]
    [TestCase(404, "not_found")]
    [TestCase(410, "gone")]
    [TestCase(429, "too_many_requests")]
    [TestCase(500, "unexpected")]
    public async Task Empty_error_answer_becomes_a_problem_with_code_and_trace_id(int status, string code)
    {
        using var host = new HostBuilder()
            .ConfigureWebHost(web => web.UseTestServer()
                .ConfigureServices(services => services.AddApiProblemDetails())
                .Configure(app =>
                {
                    app.UseStatusCodePages();
                    app.Run(context =>
                    {
                        context.Response.StatusCode = status;
                        return Task.CompletedTask;
                    });
                }))
            .Build();
        await host.StartAsync();

        var response = await host.GetTestClient().GetAsync(new Uri("/", UriKind.Relative));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Multiple(() =>
        {
            Assert.That((int)response.StatusCode, Is.EqualTo(status));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(json.RootElement.GetProperty("code").GetString(), Is.EqualTo(code));
            Assert.That(json.RootElement.GetProperty("traceId").GetString(), Is.Not.Empty);
        });
    }
}
