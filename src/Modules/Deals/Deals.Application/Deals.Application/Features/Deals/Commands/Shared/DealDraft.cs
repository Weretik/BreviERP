using Deals.Application.Features.Deals.Shared;

namespace Deals.Application.Features.Deals.Commands.Shared;

/// <summary>
/// Turns a <see cref="DealInput"/> into the deal's value objects (DEAL-002 D3): Brevi lines priced as quantity × price, the
/// deal's sum the sum of its lines when it has any, else the typed sum; the retro bonus is checked against that sum.
/// </summary>
public static class DealDraft
{
    /// <summary>
    /// The opening date when the form sends none (DEAL-004 R-02): the prepayment day when it is marked for the first time,
    /// else the saved date, else now.
    /// </summary>
    public static DateTimeOffset DefaultOpenedAt(DealInput input, Deal? deal, DateTimeOffset now) =>
        input.PrepaidOn is { } prepaidOn && deal?.PrepaidOn is null ? DealPeriod.StartOf(prepaidOn) : deal?.OpenedAt ?? now;

    public static DomainResult<(DealDetails Details, IReadOnlyList<DealLineContent> Lines)> Build(DealInput input,
        DealCustomer customer, DealResponsible responsible, DateTimeOffset openedAt)
    {
        ArgumentNullException.ThrowIfNull(input);
        var lines = new List<DealLineContent>(input.Lines.Count);
        foreach (var line in input.Lines)
        {
            var priced = DealLineContent.Priced(line.Title, line.Sku, line.Quantity, line.Price);
            if (priced.IsFailure) return priced.Error!;
            lines.Add(priced.Value);
        }

        var total = DealTotal.Create(lines.Count > 0 ? lines.Sum(x => x.Total) : input.Total, input.Currency);
        if (total.IsFailure) return total.Error!;

        var details = DealDetails.Create(input.Title, customer, responsible, input.FunnelName, input.StageName,
            total.Value, input.RetroBonus, input.Comment, input.Result, input.OpenedAt ?? openedAt, input.ClosedAt);
        if (details.IsFailure) return details.Error!;
        return (details.Value, lines);
    }
}
