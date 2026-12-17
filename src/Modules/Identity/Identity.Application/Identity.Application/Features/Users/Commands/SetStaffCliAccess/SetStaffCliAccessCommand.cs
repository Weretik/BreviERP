namespace Identity.Application.Features.Users.Commands.SetStaffCliAccess;

/// <summary>
/// The director's switch «Доступ через CLI» on «Користувачі» (CLI-001 D3): a target value, not a toggle, so a repeat
/// changes nothing.
/// </summary>
public sealed record SetStaffCliAccessCommand(int UserId, bool Allowed) : ICommand<Result>;
