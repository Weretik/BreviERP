using Accounting.Application.Features.Receivables.Shared;

namespace Accounting.Application.Features.Receivables.Commands.SetReceivablesStartDate;

/// <summary>
/// Sets or clears «Дата початку обліку боргів клієнтів» (REC-001 R-01, R-06): <c>Version</c> is the one the director
/// saw, 0 when the date was never set; <c>By</c> is the staff e-mail.
/// </summary>
public sealed record SetReceivablesStartDateCommand(DateOnly? StartDate, int Version, string By)
    : ICommand<Result<ReceivablesPolicyResponse>>;
