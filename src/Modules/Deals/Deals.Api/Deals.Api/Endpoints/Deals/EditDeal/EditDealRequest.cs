using Deals.Application.Features.Deals.Commands.Shared;

namespace Deals.Api.Endpoints.Deals.EditDeal;

/// <summary>Body of «Редагувати»: every field and line as a whole, and the <paramref name="Version"/> the card showed.</summary>
public sealed record EditDealRequest(
    int Version,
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
