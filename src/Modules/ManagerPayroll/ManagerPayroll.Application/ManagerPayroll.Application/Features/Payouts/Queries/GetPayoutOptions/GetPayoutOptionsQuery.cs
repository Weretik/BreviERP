namespace ManagerPayroll.Application.Features.Payouts.Queries.GetPayoutOptions;

/// <summary>Accounts and expense categories of «Бухгалтерія» for «Виплатити».</summary>
public sealed record GetPayoutOptionsQuery : IQuery<Result<PayoutChoices>>;
