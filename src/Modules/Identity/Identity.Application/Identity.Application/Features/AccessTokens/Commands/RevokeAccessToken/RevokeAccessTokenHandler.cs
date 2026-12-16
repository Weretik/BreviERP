using Identity.Application.Abstractions.AccessTokens;
using Identity.Domain.AccessTokens;

namespace Identity.Application.Features.AccessTokens.Commands.RevokeAccessToken;

/// <summary>
/// Revokes an own token (CLI-001 SC-09). Someone else's token answers 404 like a missing one, so nobody learns which
/// ids exist. Revoking again is a success that changes nothing (state check).
/// </summary>
public sealed class RevokeAccessTokenHandler(ICurrentActor actors, IAccessTokenRepository tokens, TimeProvider time)
    : ICommandHandler<RevokeAccessTokenCommand, Result>
{
    public async ValueTask<Result> Handle(RevokeAccessTokenCommand command, CancellationToken cancellationToken)
    {
        if (actors.Current is not { } actor) return Result.Unauthorized();

        var token = await tokens.GetAsync(new AccessTokenId(command.Id), cancellationToken);
        if (token is null || token.Owner != new UserId(actor.UserId)) return AccessTokenErrors.NotFound.ToResult();
        if (token.RevokedAt is not null) return Result.Success();

        token.Revoke(time.GetUtcNow());
        await tokens.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
