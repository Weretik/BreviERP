using Crm.Api.DependencyInjection;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Crm.Api;
using Mediator;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Identity.Api.DependencyInjection;

namespace IntegrationTests.Crm.Support;

internal sealed class CrmApiTestHost(WebApplication app, HttpClient client, Mock<ISender> sender) : IAsyncDisposable
{
    public HttpClient Client { get; } = client;
    public Mock<ISender> Sender { get; } = sender;

    /// <summary>A test host with the Crm endpoints, or the ones <paramref name="map"/> maps (Counterparties shares it, CP-001).</summary>
    public static async Task<CrmApiTestHost> CreateAsync(Action<IServiceCollection>? configure = null,
        Action<WebApplication>? map = null)
    {
        var sender = new Mock<ISender>();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(sender.Object);
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("CatalogRead", policy => policy.RequireRole("User", "Manager", "Admin"));
        });
        // «Права доступу»: `access:` policies with the catalogue defaults.
        builder.Services.AddAccessPolicies();

        configure?.Invoke(builder.Services);
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        if (map is null) app.MapCrmEndpoints();
        else map(app);
        await app.StartAsync();
        return new(app, app.GetTestClient(), sender);
    }

    public static IDisposable AsRole(HttpClient client, string role, string userId)
    {
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        client.DefaultRequestHeaders.Add("X-Test-UserId", userId);
        return new HeaderRemoval(client);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await app.DisposeAsync();
    }

    private sealed class HeaderRemoval(HttpClient client) : IDisposable
    {
        public void Dispose()
        {
            client.DefaultRequestHeaders.Remove("X-Test-Role");
            client.DefaultRequestHeaders.Remove("X-Test-UserId");
        }
    }

    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Role", out var role))
                return Task.FromResult(AuthenticateResult.NoResult());
            var claims = new List<Claim> { new(ClaimTypes.Role, role.ToString()) };
            if (Request.Headers.TryGetValue("X-Test-UserId", out var userId))
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
            var identity = new ClaimsIdentity(claims, Scheme.Name, ClaimTypes.Name, ClaimTypes.Role);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
