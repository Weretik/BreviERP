namespace Identity.Application.Security.Policies;

public static class PolicyNames
{
    public const string RequireAdminRole = "RequireAdminRole";
    public const string RequireManagerRole = "RequireManagerRole";
    public const string RequireTenantAccess = "RequireTenantAccess";
    public const string CanManageUsers = "CanManageUsers";
    public const string CanManageOrders = "CanManageOrders";
    public const string CatalogRead = "CatalogRead";
    public const string OwnProfile = "OwnProfile";
    public const string OrderCreate = "OrderCreate";

    /// <summary>Only the browser session cookie signs in, never an access token (CLI-001 D7: a token cannot manage tokens).</summary>
    public const string CookieSessionOnly = "CookieSessionOnly";

    /// <summary>Only the director (CLI-001 D3, D7).</summary>
    public const string Director = "Director";
}
