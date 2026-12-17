using Identity.Application.Abstractions.AccessTokens;
using Identity.Domain.AccessTokens;
using Identity.Domain.Authorization.Roles;

namespace Identity.Application.Features.AccessTokens.Commands.RevokeStaffAccessToken;

/// <summary>
/// Only the director revokes another person's token (403 otherwise). A token of another person than
/// <c>UserId</c> answers 404 like a missing one; revoking again changes nothing (state check).
/// </summary>
public sealed class RevokeStaffAccessTokenHandler(ICurrentActor actors, IAccessTokenRepository tokens, TimeProvider time)
    : ICommandHandler<RevokeStaffAccessTokenCommand, Result>
{
    public async ValueTask<Result> Handle(RevokeStaffAccessTokenCommand command, CancellationToken cancellationToken)
    {
        if (actors.Current is not { } actor) return Result.Unauthorized();
        if (!actor.Roles.Contains(RoleNames.Director)) return AccessTokenErrors.DirectorOnly.ToResult();

        var token = await tokens.GetAsync(new AccessTokenId(command.TokenId), cancellationToken);
        if (token is null || token.Owner != new UserId(command.UserId)) return AccessTokenErrors.NotFound.ToResult();
        if (token.RevokedAt is not null) return Result.Success();

        token.Revoke(time.GetUtcNow());
        await tokens.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
