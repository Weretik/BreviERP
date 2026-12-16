namespace Identity.Application.Features.AccessTokens.Commands.RevokeStaffAccessToken;

/// <summary>The director revokes a token of a staff member on «Користувачі» (CLI-001 D7).</summary>
public sealed record RevokeStaffAccessTokenCommand(int UserId, Guid TokenId) : ICommand<Result>;
