using Microsoft.AspNetCore.Authentication.Cookies;
using Identity.Infrastructure.Integrations.AspNetIdentity;
using Identity.Infrastructure.Integrations.AspNetIdentity.AccessTokens;

namespace Identity.Infrastructure.DependencyInjection;

/// <summary>
/// Registers the two sign-in schemes of BreviERP: the session cookie of the admin (ADR-0003) and the personal access
/// token of the CLI (ADR-0026). A selector sends each request to one of them.
/// </summary>
internal static class IdentityAuthenticationExtensions
{
    internal static IServiceCollection AddIdentityAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var cookieSessionOptions = configuration
            .GetSection(IdentityCookieSessionOptions.SectionName)
            .Get<IdentityCookieSessionOptions>() ?? new IdentityCookieSessionOptions();

        // All Identity cookie schemes, because SignInManager.SignOutAsync signs out of each of them. The default is the
        // selector: «Bearer brv_…» goes to the token scheme, everything else to the cookie as before (CLI-001 D1).
        services
            .AddAuthentication(AccessTokenDefaults.SelectorScheme)
            .AddPolicyScheme(AccessTokenDefaults.SelectorScheme, "Cookie or access token", options =>
                options.ForwardDefaultSelector = context => IsAccessToken(context.Request)
                    ? AccessTokenDefaults.Scheme
                    : IdentityConstants.ApplicationScheme)
            .AddScheme<AuthenticationSchemeOptions, AccessTokenAuthenticationHandler>(AccessTokenDefaults.Scheme, null)
            .AddIdentityCookies();
        services.AddScoped<AccessTokenSignIn>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = cookieSessionOptions.CookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = cookieSessionOptions.RequireSecure
                ? CookieSecurePolicy.Always
                : CookieSecurePolicy.SameAsRequest;
            options.Cookie.IsEssential = true;
            options.ExpireTimeSpan = TimeSpan.FromDays(cookieSessionOptions.LifetimeDays);
            options.SlidingExpiration = true;
            // An API answers with status codes; Admin shows the login or "no access" page.
            options.Events.OnRedirectToLogin = context => WriteStatusAsync(context, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => WriteStatusAsync(context, StatusCodes.Status403Forbidden);
        });

        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.FromMinutes(cookieSessionOptions.SecurityStampValidationMinutes));

        return services;
    }

    private static bool IsAccessToken(HttpRequest request) =>
        request.Headers.Authorization.ToString().StartsWith("Bearer " + AccessTokenFormat.Marker, StringComparison.Ordinal);

    private static Task WriteStatusAsync(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
    {
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
