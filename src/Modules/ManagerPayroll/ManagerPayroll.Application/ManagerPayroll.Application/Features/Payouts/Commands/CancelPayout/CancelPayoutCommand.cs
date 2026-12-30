namespace ManagerPayroll.Application.Features.Payouts.Commands.CancelPayout;

/// <summary>«Скасувати виплату» (MPAY-001 R-10).</summary>
public sealed record CancelPayoutCommand(Guid PayoutId, string By) : ICommand<Result>;
