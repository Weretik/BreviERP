namespace Deals.Application.Features.Deals.Commands.Shared;

/// <summary>
/// Turns a <see cref="DealInput"/> into the deal's value objects (DEAL-002 D3): Brevi lines priced as quantity × price, the
/// deal's sum the sum of its lines when it has any, else the typed sum.
/// </summary>
public static class DealDraft
{
    public static DomainResult<(DealDetails Details, IReadOnlyList<DealLineContent> Lines)> Build(DealInput input,
        DealCustomer customer, DateTimeOffset openedAt)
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

        var details = DealDetails.Create(input.Title, customer, input.ResponsibleName, input.FunnelName,
            input.StageName, total.Value, input.Comment, input.Result, input.OpenedAt ?? openedAt, input.ClosedAt);
        if (details.IsFailure) return details.Error!;
        return (details.Value, lines);
    }
}
