using System.Linq.Expressions;
using BuildingBlocks.Domain.Identifiers.People;
using Deals.Application.Features.Deals.Shared;
using Deals.Domain.Sales;

namespace Deals.Application.Features.Sales.Shared;

/// <summary>The columns of a deal the sales need, read without tracking; the rule is <see cref="DealSaleRule"/>.</summary>
public sealed record DealSaleRow(
    DealId Id,
    string Title,
    Guid? CustomerId,
    string? CustomerName,
    UserId? ResponsibleUserId,
    string? ResponsibleName,
    string? StageName,
    string? Result,
    DateTimeOffset OpenedAt,
    DateOnly? PrepaidOn,
    decimal Total,
    decimal RetroBonus,
    string Currency)
{
    internal static readonly Expression<Func<Deal, DealSaleRow>> Projection = x => new DealSaleRow(x.Id, x.Title,
        x.CustomerPublicId, x.CustomerName, x.ResponsibleUserId, x.ResponsibleName, x.StageName, x.Result, x.OpenedAt,
        x.PrepaidOn, x.Total.Amount, x.RetroBonus, x.Total.Currency);

    public DealSaleExclusion? Exclusion => DealSaleRule.Exclusion(PrepaidOn, Result, Currency);
    public DateOnly OpenedOn => DealPeriod.DayOf(OpenedAt);

    /// <summary>The sum without the retro bonus.</summary>
    public decimal Net => Total - RetroBonus;
}
