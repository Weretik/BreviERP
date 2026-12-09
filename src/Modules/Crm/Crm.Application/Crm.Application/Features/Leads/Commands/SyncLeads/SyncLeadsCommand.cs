using Crm.Application.Features.Leads.Shared;

namespace Crm.Application.Features.Leads.Commands.SyncLeads;

/// <summary>
/// «Синхронізувати зараз» (R-03, R-16): the sheet, then KeepinCRM. The daily job runs them as two steps: `leads`
/// (<paramref name="Keepin"/> false) and `keepin-leads` (<paramref name="Sheet"/> false).
/// </summary>
public sealed record SyncLeadsCommand(bool Sheet = true, bool Keepin = true) : ICommand<Result<LeadSyncResponse>>;

public sealed class SyncLeadsValidator : AbstractValidator<SyncLeadsCommand>
{
    public SyncLeadsValidator() =>
        RuleFor(x => x).Must(x => x.Sheet || x.Keepin).WithMessage("Оберіть, що синхронізувати.");
}
