namespace ManagerPayroll.Application.Features.Payouts.Shared;

/// <summary>
/// What the outbox carries about a payout's expense: where to file it and who did it. The sum, day and name come from the
/// payout itself; a cancelled payout has no row, so its expense is voided.
/// </summary>
public sealed record PayoutExpenseNote(Guid PayoutId, Guid AccountId, Guid CategoryId, string By);
