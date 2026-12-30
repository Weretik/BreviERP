using Deals.Application.Features.Deals.Commands.Shared;

namespace Deals.Api.Endpoints.Deals.CreateDeal;

/// <summary>Body of «Нова угода»: <paramref name="RequestId"/> is made when the form opens and reused on a retry.</summary>
public sealed record CreateDealRequest(
    Guid? RequestId,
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
