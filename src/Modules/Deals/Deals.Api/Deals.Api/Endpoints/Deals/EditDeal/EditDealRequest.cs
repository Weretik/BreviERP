using Deals.Application.Features.Deals.Commands.Shared;

namespace Deals.Api.Endpoints.Deals.EditDeal;

/// <summary>Body of «Редагувати»: every field and line as a whole, and the <paramref name="Version"/> the card showed.</summary>
public sealed record EditDealRequest(
    int Version,
    string Title,
    Guid? CustomerId,
    int? ResponsibleUserId,
    string? FunnelName,
    string? StageName,
    decimal Total,
    string? Currency,
    decimal RetroBonus,
    string? Comment,
    string? Result,
    DateTimeOffset? OpenedAt,
    DateTimeOffset? ClosedAt,
    IReadOnlyList<DealLineInput> Lines,
    Guid? LegalEntityId = null,
    DateOnly? PrepaidOn = null)
{
    public DealInput ToInput() => new(Title, CustomerId, ResponsibleUserId, FunnelName, StageName, Total, Currency,
        RetroBonus, Comment, Result, OpenedAt, ClosedAt, Lines, LegalEntityId, PrepaidOn);
}
