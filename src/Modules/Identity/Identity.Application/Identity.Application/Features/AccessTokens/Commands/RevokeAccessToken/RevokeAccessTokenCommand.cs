namespace Identity.Application.Features.AccessTokens.Commands.RevokeAccessToken;

/// <summary>«Відкликати» one of the signed-in person's own tokens (CLI-001 SC-09).</summary>
public sealed record RevokeAccessTokenCommand(Guid Id) : ICommand<Result>;
