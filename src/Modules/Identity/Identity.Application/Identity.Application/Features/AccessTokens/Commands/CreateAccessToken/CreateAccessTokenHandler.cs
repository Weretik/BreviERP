using Identity.Application.Abstractions.AccessTokens;
using Identity.Domain.AccessTokens;

namespace Identity.Application.Features.AccessTokens.Commands.CreateAccessToken;

/// <summary>
/// Makes a token for the signed-in person (CLI-001 SC-01, SC-02, SC-11): only with CLI access, at most five working
/// ones. A repeat makes a second token (no request key: not money, stock or a message); the limit bounds it.
/// </summary>
public sealed class CreateAccessTokenHandler(
    ICurrentActor actors,
    ICliAccess cliAccess,
    IAccessTokenGenerator generator,
    IAccessTokenRepository tokens,
    TimeProvider time) : ICommandHandler<CreateAccessTokenCommand, Result<CreatedAccessToken>>
{
    public async ValueTask<Result<CreatedAccessToken>> Handle(CreateAccessTokenCommand command,
        CancellationToken cancellationToken)
    {
        if (actors.Current is not { } actor) return Result<CreatedAccessToken>.Unauthorized();
        var owner = new UserId(actor.UserId);
        if (!await cliAccess.AllowsAsync(owner, cancellationToken))
            return AccessTokenErrors.CliAccessDenied.ToResult<CreatedAccessToken>();

        var lifetime = command.LifetimeDays is { } days
            ? AccessTokenLifetime.FromDays(days)
            : AccessTokenLifetime.Default;
        if (lifetime.IsFailure) return lifetime.Error!.ToResult<CreatedAccessToken>();

        var now = time.GetUtcNow();
        var active = await tokens.CountActiveAsync(owner, now, cancellationToken);
        var generated = generator.Generate();
        var created = AccessToken.Create(owner, command.Name, generated.Hash, generated.Prefix, lifetime.Value, active, now);
        if (created.IsFailure) return created.Error!.ToResult<CreatedAccessToken>();

        var token = created.Value;
        tokens.Add(token);
        await tokens.SaveChangesAsync(cancellationToken);

        return Result.Success(new CreatedAccessToken(token.Id.Value, token.Name, generated.Token, token.Prefix.Value,
            token.ExpiresAt));
    }
}
