using Identity.Application.Abstractions.AccessTokens;
using Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;
using Identity.Domain.AccessTokens;
using Identity.Domain.Authorization.Roles;

namespace Identity.Application.Features.AccessTokens.Queries.GetStaffAccessTokens;

/// <summary>Only the director lists another person's tokens (403 otherwise); never the token or its hash.</summary>
public sealed class GetStaffAccessTokensHandler(ICurrentActor actors, IAccessTokenReadRepository reads)
    : IQueryHandler<GetStaffAccessTokensQuery, Result<IReadOnlyList<AccessTokenListItem>>>
{
    public async ValueTask<Result<IReadOnlyList<AccessTokenListItem>>> Handle(GetStaffAccessTokensQuery query,
        CancellationToken cancellationToken)
    {
        if (actors.Current is not { } actor) return Result<IReadOnlyList<AccessTokenListItem>>.Unauthorized();
        if (!actor.Roles.Contains(RoleNames.Director))
            return AccessTokenErrors.DirectorOnly.ToResult<IReadOnlyList<AccessTokenListItem>>();

        return Result.Success(await reads.ListAsync(new UserId(query.UserId), cancellationToken));
    }
}
