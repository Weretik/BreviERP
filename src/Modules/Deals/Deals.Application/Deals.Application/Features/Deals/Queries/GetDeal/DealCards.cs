namespace Deals.Application.Features.Deals.Queries.GetDeal;

/// <summary>
/// The card of one deal as a projection without tracking (database rules 1): read by «Угоди» and answered by «Нова угода»
/// and «Редагувати», so all three return the same shape.
/// </summary>
public static class DealCards
{
    public static async Task<DealDetailDto?> ReadAsync(IDealsDbContext db, DealId id, CancellationToken cancellationToken)
    {
        var row = await db.Deals.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.Title, x.CustomerPublicId, x.CustomerName, x.LegalEntityId, x.LegalEntityName,
                x.LegalEntityTaxCode, x.ResponsibleUserId, x.ResponsibleName, x.FunnelName,
                x.StageName, x.Total.Amount, x.Total.Currency, x.RetroBonus, x.Comment, x.Result, x.OpenedAt, x.ClosedAt, x.KeepinCrmAgreementId,
                x.KeepinCrmUpdatedAt, x.CreatedAt, x.UpdatedAt, x.Version, x.KeepinCrmSyncedVersion, x.PrepaidOn,
                Lines = x.Lines.OrderBy(l => l.Position)
                    .Select(l => new DealLineDto(l.Position, l.Title, l.Sku, l.Quantity, l.Price, l.Total)).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null) return null;

        var changedInBrevi = row.KeepinCrmSyncedVersion is { } synced && synced != row.Version;
        return new DealDetailDto(row.Id.Value, row.Title, row.CustomerPublicId, row.CustomerName,
            row.LegalEntityId?.Value, row.LegalEntityName, row.LegalEntityTaxCode,
            row.ResponsibleUserId?.Value, row.ResponsibleName, row.FunnelName, row.StageName, row.Amount, row.Currency,
            row.RetroBonus, row.Amount - row.RetroBonus, row.Comment, row.Result,
            row.OpenedAt, row.ClosedAt, row.KeepinCrmAgreementId?.Value, row.KeepinCrmUpdatedAt, row.CreatedAt,
            row.UpdatedAt, row.Version, changedInBrevi, row.Lines, row.PrepaidOn);
    }
}
