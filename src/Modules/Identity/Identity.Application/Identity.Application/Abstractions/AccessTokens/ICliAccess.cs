namespace Identity.Application.Abstractions.AccessTokens;

/// <summary>
/// Whether a person may use the CLI (CLI-001 D3): the director always, anyone else only when the director turned on
/// «Доступ через CLI» on their card.
/// </summary>
public interface ICliAccess
{
    Task<bool> AllowsAsync(UserId person, CancellationToken cancellationToken);
}
