using BuildingBlocks.Application;
using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Customers.Leads;
using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared;
using Crm.Application.Features.Leads.Shared.Access;
using Crm.Application.Features.Leads.Shared.Calling;
using Crm.Application.Features.Leads.Shared.Converting;
using Crm.Application.Features.Leads.Shared.Persistence;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Errors;

namespace Crm.Application.Features.Leads.Commands.ConvertLead;

/// <summary>
/// Holds the lead, gives it to a client card of Counterparties, then saves the link. The two modules have no common
/// transaction: when the last save fails, the card already has the lead, and the next attempt finishes with that card
/// (LEAD-003 «Transaction»). A repeat with the same <c>requestId</c> returns the converted lead.
/// </summary>
public sealed class ConvertLeadHandler(ILeadStore store, ILeadClients clients, LeadResponsible responsible, TimeProvider clock)
    : ICommandHandler<ConvertLeadCommand, Result<LeadDetailResponse>>
{
    public async ValueTask<Result<LeadDetailResponse>> Handle(ConvertLeadCommand command, CancellationToken cancellationToken)
    {
        var input = command.Input;
        var request = RequestKey.Create(input.RequestId, RequestKeys.Hash(command with { Input = input with { RequestId = Guid.Empty } }));

        await using var scope = await store.HoldAsync(command.Id, cancellationToken);
        var lead = await store.LoadAsync(command.Id, cancellationToken);
        if (lead is null) return Result.NotFound(LeadMessages.NotFound);
        if (lead.ConversionRequestId == request.Id)
            return request.Matches(lead.ConversionRequestHash)
                ? Result.Success(await store.DetailAsync(lead, clock.GetUtcNow(), cancellationToken))
                : RequestKeys.Conflict<LeadDetailResponse>();
        if (lead.IsConverted) return LeadErrors.AlreadyClient(lead.ConvertedCustomerName).ToResult<LeadDetailResponse>();
        if (lead.Version != input.Version) return Result.Conflict(LeadMessages.Stale);

        var people = await responsible.ResolveAsync(lead, command.Actor, input.ResponsibleUserId, cancellationToken);
        if (!people.IsSuccess) return people.Map(_ => default(LeadDetailResponse)!);
        var (by, newOwner) = people.Value;
        var allowed = lead.CanConvert(newOwner);
        if (allowed.IsFailure) return allowed.Error!.ToResult<LeadDetailResponse>();

        var search = LeadClientSearch.Of(lead, input.TaxCode);
        if (input.CustomerPublicId is null
            && await RefuseNewAsync(search, input.ConfirmNew, cancellationToken) is { } refused)
            return refused.ToResult<LeadDetailResponse>();

        var card = new LeadClientCard(search, lead.WhomToCall, (newOwner?.UserId ?? lead.OwnerUserId)!.Value.Value,
            by.UserId.Value, request.Id);
        var accepted = await clients.AcceptAsync(input.CustomerPublicId, card, cancellationToken);
        if (!accepted.IsSuccess) return accepted.Map(_ => default(LeadDetailResponse)!);

        var now = clock.GetUtcNow();
        var converted = lead.Convert(accepted.Value, newOwner, by, request, now);
        if (converted.IsFailure) return converted.Error!.ToResult<LeadDetailResponse>();
        if (!await store.TrySaveAsync(cancellationToken)) return Result.Conflict(LeadMessages.Stale);
        await scope.CommitAsync(cancellationToken);
        return Result.Success(await store.DetailAsync(lead, now, cancellationToken));
    }

    /// <summary>Checked here too, not only in the window (R-04). Null when a new card may be made.</summary>
    private async Task<Error?> RefuseNewAsync(LeadClientSearch search, bool confirmed, CancellationToken cancellationToken)
    {
        var matches = await clients.FindMatchesAsync(search, cancellationToken);
        if (matches.Any(x => x.HasLead)) return null; // The card of an unfinished attempt is taken, not a new one.
        if (matches.FirstOrDefault(x => x.IsSame) is { } same) return LeadErrors.ClientExists(same.Name);
        return !confirmed && matches.Count > 0 ? LeadErrors.ClientSimilar(matches[0].Name) : null;
    }
}
