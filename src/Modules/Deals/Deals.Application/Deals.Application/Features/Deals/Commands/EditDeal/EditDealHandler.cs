using BuildingBlocks.Application.Idempotency;
using Deals.Application.Abstractions.Counterparties;
using Deals.Application.Abstractions.Identity;
using Deals.Application.Features.Deals.Commands.Shared;
using Deals.Application.Features.Deals.Queries.GetDeal;

namespace Deals.Application.Features.Deals.Commands.EditDeal;

/// <summary>
/// Changes a deal made in Brevi or imported from KeepinCRM (DEAL-002 R-03): a stale version or a racing save answers 409,
/// nothing different writes nothing. A newly chosen client or responsible must be active; the same one keeps its name
/// snapshot; a new stage must be one of «Етапи угод» (DEAL-003).
/// </summary>
public sealed class EditDealHandler(IDealRepository deals, IDealsDbContext db, IDealCustomerLookup customers,
    IDealStaffLookup staff, TimeProvider time) : ICommandHandler<EditDealCommand, Result<DealDetailDto>>
{
    public async ValueTask<Result<DealDetailDto>> Handle(EditDealCommand command, CancellationToken cancellationToken)
    {
        var deal = await deals.GetAsync(new DealId(command.Id), cancellationToken);
        if (deal is null) return DealErrors.NotFound.ToResult<DealDetailDto>();
        if (deal.Version != command.Version) return DealErrors.Stale.ToResult<DealDetailDto>();

        var client = await ClientAsync(deal, command.Input.CustomerId, cancellationToken);
        if (client.IsFailure) return client.Error!.ToResult<DealDetailDto>();

        var choices = new DealChoices(db, staff);
        var stage = await choices.CheckStageAsync(command.Input.StageName, deal, cancellationToken);
        if (stage.IsFailure) return stage.Error!.ToResult<DealDetailDto>();
        var responsible = await choices.ResponsibleAsync(command.Input.ResponsibleUserId, deal, cancellationToken);
        if (responsible.IsFailure) return responsible.Error!.ToResult<DealDetailDto>();

        var now = time.GetUtcNow();
        var draft = DealDraft.Build(command.Input, client.Value, responsible.Value, deal.OpenedAt);
        if (draft.IsFailure) return draft.Error!.ToResult<DealDetailDto>();
        var edited = deal.Edit(draft.Value.Details, draft.Value.Lines, now);
        if (edited.IsFailure) return edited.Error!.ToResult<DealDetailDto>();

        if (edited.Value)
        {
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.IsRace())
            {
                return DealErrors.Stale.ToResult<DealDetailDto>();
            }
        }

        return Result.Success((await DealCards.ReadAsync(db, deal.Id, cancellationToken))!);
    }

    private async Task<DomainResult<DealCustomer>> ClientAsync(Deal deal, Guid? customerId,
        CancellationToken cancellationToken)
    {
        if (customerId is not { } id) return DealCustomer.Create(null, deal.CustomerName);
        if (id == deal.CustomerPublicId) return DealCustomer.Create(id, deal.CustomerName);
        var customer = await customers.FindActiveAsync(id, cancellationToken);
        if (customer is null) return DealErrors.CustomerNotFound;
        var name = customer.Name.Length <= Deal.NameMaxLength ? customer.Name : customer.Name[..Deal.NameMaxLength];
        return DealCustomer.Create(customer.PublicId, name);
    }
}
