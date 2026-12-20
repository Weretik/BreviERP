using Accounting.Application.Features.Receivables.Shared;

namespace Accounting.Application.Features.Receivables.Commands.SetCustomerOpeningBalance;

/// <summary>
/// Enters, changes or (with 0) removes the client's «Початковий залишок» in kopecks (REC-001 R-04, R-06):
/// <c>Version</c> is the one the director saw, 0 when none was entered.
/// </summary>
public sealed record SetCustomerOpeningBalanceCommand(Guid CustomerId, long AmountMinor, string? Comment, int Version,
    string By) : ICommand<Result<CustomerOpeningBalanceResponse>>;
