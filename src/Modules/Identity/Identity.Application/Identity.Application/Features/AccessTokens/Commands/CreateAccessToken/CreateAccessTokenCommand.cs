namespace Identity.Application.Features.AccessTokens.Commands.CreateAccessToken;

/// <summary>
/// «Створити токен» in «Мій кабінет» (CLI-001 SC-01): a name the person chooses and 7, 30 or 90 days (30 when empty).
/// </summary>
public sealed record CreateAccessTokenCommand(string Name, int? LifetimeDays) : ICommand<Result<CreatedAccessToken>>;
