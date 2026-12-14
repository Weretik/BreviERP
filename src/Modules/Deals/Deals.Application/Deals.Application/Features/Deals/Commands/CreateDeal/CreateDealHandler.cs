using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain;
using Deals.Application.Abstractions.Counterparties;
using Deals.Application.Abstractions.Identity;
using Deals.Application.Features.Deals.Commands.Shared;
using Deals.Application.Features.Deals.Queries.GetDeal;

namespace Deals.Application.Features.Deals.Commands.CreateDeal;

/// <summary>
/// Adds the deal under its <c>requestId</c> (DEAL-002 R-01, R-02; idempotency rules 2): a repeat returns the first deal,
/// the same id with other data answers 409, a copy that loses the race answers the winner. The client and the
/// responsible must be active, the stage one of «Етапи угод» (DEAL-003).
/// </summary>
public sealed class CreateDealHandler(IDealRepository deals, IDealsDbContext db, IDealCustomerLookup customers,
    IDealStaffLookup staff, TimeProvider time) : ICommandHandler<CreateDealCommand, Result<DealDetailDto>>
{
    public async ValueTask<Result<DealDetailDto>> Handle(CreateDealCommand command, CancellationToken cancellationToken)
    {
        var request = RequestKeys.Of(command.RequestId, command with { RequestId = null });
        if (await SavedAsync(request, cancellationToken) is { } saved) return saved;

        if (command.Input.CustomerId is not { } customerId) return DealErrors.CustomerRequired.ToResult<DealDetailDto>();
        var customer = await customers.FindActiveAsync(customerId, cancellationToken);
        if (customer is null) return DealErrors.CustomerNotFound.ToResult<DealDetailDto>();
        var client = DealCustomer.Create(customer.PublicId, Cut(customer.Name));
        if (client.IsFailure) return client.Error!.ToResult<DealDetailDto>();

        var choices = new DealChoices(db, staff);
        var stage = await choices.CheckStageAsync(command.Input.StageName, null, cancellationToken);
        if (stage.IsFailure) return stage.Error!.ToResult<DealDetailDto>();
        var responsible = await choices.ResponsibleAsync(command.Input.ResponsibleUserId, null, cancellationToken);
        if (responsible.IsFailure) return responsible.Error!.ToResult<DealDetailDto>();

        var now = time.GetUtcNow();
        var draft = DealDraft.Build(command.Input, client.Value, responsible.Value, now);
        if (draft.IsFailure) return draft.Error!.ToResult<DealDetailDto>();
        var created = Deal.Create(draft.Value.Details, draft.Value.Lines, request, now);
        if (created.IsFailure) return created.Error!.ToResult<DealDetailDto>();

        deals.Add(created.Value);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // Another copy of this request was saved first.
            deals.Forget(created.Value);
            if (await SavedAsync(request, cancellationToken) is { } other) return other;
            throw;
        }

        var card = await DealCards.ReadAsync(db, created.Value.Id, cancellationToken);
        return Result.Created(card!);
    }

    private async Task<Result<DealDetailDto>?> SavedAsync(RequestKey? request, CancellationToken cancellationToken)
    {
        if (request is not { } key) return null;
        var saved = await db.Deals.IgnoreQueryFilters().AsNoTracking().Where(x => x.RequestId == key.Id)
            .Select(x => new { x.Id, x.RequestHash, x.DeletedAt }).SingleOrDefaultAsync(cancellationToken);
        if (saved is null) return null;
        if (!key.Matches(saved.RequestHash)) return RequestKeys.Conflict<DealDetailDto>();
        if (saved.DeletedAt is not null) return DealErrors.NotFound.ToResult<DealDetailDto>();
        return Result.Success((await DealCards.ReadAsync(db, saved.Id, cancellationToken))!);
    }

    /// <summary>A client's name longer than the snapshot column is cut, as the import does.</summary>
    private static string Cut(string name) => name.Length <= Deal.NameMaxLength ? name : name[..Deal.NameMaxLength];
}
