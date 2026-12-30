namespace ManagerPayroll.Application.Features.Payouts.Commands.CreatePayout;

/// <summary>«Виплатити» (MPAY-001 R-06): the whole salary of a manager for a month.</summary>
/// <param name="RequestId">Made when the dialog opens and reused on a retry.</param>
/// <param name="ExpectedAmount">The sum the page showed.</param>
/// <param name="By">Who marked it.</param>
public sealed record CreatePayoutCommand(Guid RequestId, string Month, int UserId, Guid AccountId, Guid CategoryId,
    DateOnly PaidOn, decimal ExpectedAmount, string By) : ICommand<Result>;
