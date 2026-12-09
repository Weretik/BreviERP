using BuildingBlocks.Api.Authorization;
using Identity.Application.Security.Access;
using Microsoft.AspNetCore.Authorization;

namespace Identity.Api.Access;

/// <summary>
/// Checks a request against the user's rights on «Права доступу» (<see cref="AccessCheck"/>): the action is the one the
/// policy names, else the endpoint's <see cref="AccessActionAttribute"/>, else the HTTP method's;
/// with several pages, any one that has the action is enough.
/// </summary>
public sealed class AccessRequirementHandler(IAccessGrantSource grantSource, IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<AccessRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AccessRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var http = context.Resource as HttpContext ?? httpContextAccessor.HttpContext;
        var named = requirement.Action ?? http?.GetEndpoint()?.Metadata.GetMetadata<AccessActionAttribute>()?.Action;
        var method = http?.Request.Method ?? HttpMethods.Get;
        var allowed = requirement.OtherAreaKeys is null
            ? await AccessCheck.AllowsAsync(grantSource, context.User, requirement.AreaKey, method, AccessCheck.ActionOf(named))
            : await AccessCheck.AllowsAnyAsync(grantSource, context.User, requirement.AreaKeys, method, AccessCheck.ActionOf(named));
        if (allowed) context.Succeed(requirement);
    }
}
