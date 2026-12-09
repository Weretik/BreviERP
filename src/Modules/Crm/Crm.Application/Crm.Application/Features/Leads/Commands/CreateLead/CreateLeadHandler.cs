using BuildingBlocks.Domain;
using BuildingBlocks.Application;
using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Errors;
using Crm.Domain.Leads.ValueObjects;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Application.Features.Leads.Shared.Calling;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Abstractions.Tasks;

namespace Crm.Application.Features.Leads.Commands.CreateLead;

/// <summary>
/// Adds the lead under its <c>requestId</c> (idempotency rules 2): a repeat returns the first lead, the same id with other
/// data answers 409. A company that already has a lead is 409 naming it; two copies that race are told apart after the
/// unique index refuses one.
/// </summary>
public sealed class CreateLeadHandler(ILeadStore store, ITaskStaffReader staff, TimeProvider clock)
    : ICommandHandler<CreateLeadCommand, Result<LeadDetailResponse>>
{
    public async ValueTask<Result<LeadDetailResponse>> Handle(CreateLeadCommand command, CancellationToken cancellationToken)
    {
        var input = command.Input;
        var request = RequestKeys.Of(input.RequestId, command with { Input = input with { RequestId = null } });
        if (await SavedAsync(request, cancellationToken) is { } saved) return saved;
        if (await DuplicateAsync(input.Company, cancellationToken) is { } duplicate) return duplicate;

        LeadPerson? taker = null;
        if (input.TakeForMe)
        {
            var member = await staff.FindAsync(command.Actor.UserId, cancellationToken);
            if (member is null) return Result.Forbidden(LeadMessages.ActorUnknown);
            taker = new LeadPerson(new UserId(member.UserId), member.Name);
        }

        var now = clock.GetUtcNow();
        var draft = new LeadManualDraft(input.Company, input.Phone, input.Email, input.Region, input.Industry,
            input.WhomToCall, input.Comment);
        var created = Lead.CreateManual(draft, LeadClock.KyivDate(now), now, request, taker);
        if (created.IsFailure) return created.Error!.ToResult<LeadDetailResponse>();
        var lead = created.Value;

        store.Leads.Add(lead);
        try
        {
            await store.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another copy of this request, or another lead of the same company, was saved first.
            store.Leads.Entry(lead).State = EntityState.Detached;
            if (await SavedAsync(request, cancellationToken) is { } other) return other;
            if (await DuplicateAsync(input.Company, cancellationToken) is { } taken) return taken;
            throw;
        }

        return Result.Created(await store.DetailAsync(lead, now, cancellationToken));
    }

    private async Task<Result<LeadDetailResponse>?> SavedAsync(RequestKey? request, CancellationToken cancellationToken)
    {
        if (request is not { } key) return null;
        var saved = await store.Leads.AsNoTracking().Include(x => x.Calls).AsSplitQuery()
            .SingleOrDefaultAsync(x => x.RequestId == key.Id, cancellationToken);
        if (saved is null) return null;
        return key.Matches(saved.RequestHash)
            ? Result.Success(await store.DetailAsync(saved, clock.GetUtcNow(), cancellationToken))
            : RequestKeys.Conflict<LeadDetailResponse>();
    }

    private async Task<Result<LeadDetailResponse>?> DuplicateAsync(string company, CancellationToken cancellationToken)
    {
        var key = Lead.KeyOf(company);
        var existing = await store.Leads.AsNoTracking().Where(x => x.NameKey == key)
            .Select(x => new { x.Company, x.SourceId }).SingleOrDefaultAsync(cancellationToken);
        return existing is null
            ? null
            : LeadErrors.DuplicateCompany(existing.Company, existing.SourceId).ToResult<LeadDetailResponse>();
    }
}
