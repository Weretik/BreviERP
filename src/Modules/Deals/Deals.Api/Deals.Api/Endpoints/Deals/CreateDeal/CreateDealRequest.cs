using Deals.Application.Features.Deals.Commands.Shared;

namespace Deals.Api.Endpoints.Deals.CreateDeal;

/// <summary>Body of «Нова угода»: <paramref name="RequestId"/> is made when the form opens and reused on a retry.</summary>
public sealed record CreateDealRequest(
    Guid? RequestId,
    string Title,
    Guid? CustomerId,
    string? ResponsibleName,
    string? FunnelName,
    string? StageName,
    decimal Total,
    string? Currency,
    string? Comment,
    string? Result,
    DateTimeOffset? OpenedAt,
    DateTimeOffset? ClosedAt,
    IReadOnlyList<DealLineInput> Lines)
{
    public DealInput ToInput() => new(Title, CustomerId, ResponsibleName, FunnelName, StageName, Total, Currency,
        Comment, Result, OpenedAt, ClosedAt, Lines);
}
