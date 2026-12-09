using Host.Api.DependencyInjection.Http;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HostApiTests.Access;

/// <summary>The admin runs on another origin, so it can read only the response headers CORS exposes.</summary>
public sealed class CorsExposedHeadersTests
{
    [Test]
    public void Retry_after_is_exposed_so_the_admin_can_wait_out_a_429()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Cors:AllowedOrigins:0"] = "https://admin.example.test" })
            .Build();
        using var services = new ServiceCollection().AddCorsService(configuration).BuildServiceProvider();

        var policy = services.GetRequiredService<IOptions<CorsOptions>>().Value.GetPolicy("Frontend");

        Assert.That(policy!.ExposedHeaders, Does.Contain("Retry-After"));
    }
}
