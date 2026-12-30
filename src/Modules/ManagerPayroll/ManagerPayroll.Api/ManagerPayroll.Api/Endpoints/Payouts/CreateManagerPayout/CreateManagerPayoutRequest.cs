namespace ManagerPayroll.Api.Endpoints.Payouts.CreateManagerPayout;

/// <param name="RequestId">Made when the dialog opens and reused on a retry.</param>
/// <param name="ExpectedAmount">The salary the page showed; a different one now answers 409.</param>
public sealed record CreateManagerPayoutRequest(Guid RequestId, int UserId, Guid AccountId, Guid CategoryId,
    DateOnly PaidOn, decimal ExpectedAmount);
