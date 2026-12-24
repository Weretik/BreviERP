using Deals.Application.Features.Deals.Shared;
using Deals.Application.Abstractions.KeepinCrm;

namespace Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;

/// <summary>
/// A KeepinCRM agreement in Brevi's words (DEAL-001 R-03): text is cut to the column limits so no deal is lost for a
/// long name; a missing title becomes «Угода #id»; a missing total is the sum of the lines; a missing creation time
/// keeps the deal's earlier one, so a repeat changes nothing. The responsible is the employee of the same name, else the
/// name only (DEAL-003 D3); the retro bonus is 0, KeepinCRM has none (D1).
/// </summary>
public static class KeepinCrmDealMapper
{
    public static DomainResult<(DealDetails Details, IReadOnlyList<DealLineContent> Lines)> Map(
        KeepinCrmAgreement agreement, KeepinCrmCustomerMatch? customer, DealResponsibleNameMatcher staff,
        DateTimeOffset fallbackOpenedAt)
    {
        ArgumentNullException.ThrowIfNull(agreement);
        var lines = new List<DealLineContent>(agreement.Jobs.Count);
        foreach (var job in agreement.Jobs)
        {
            var quantity = job.Quantity ?? 1m;
            var price = job.Price ?? 0m;
            var line = DealLineContent.Create(Cut(job.Title, DealLine.TitleMaxLength) ?? "Позиція", job.Sku, quantity,
                price, job.Total ?? quantity * price);
            if (line.IsFailure) return line.Error!;
            lines.Add(line.Value);
        }

        var client = customer is null
            ? DealCustomer.Create(null, Cut(agreement.ClientName, Deal.NameMaxLength))
            : DealCustomer.Create(customer.PublicId, Cut(customer.Name, Deal.NameMaxLength));
        if (client.IsFailure) return client.Error!;

        var responsibleName = Cut(agreement.ResponsibleName, Deal.NameMaxLength);
        var responsible = DealResponsible.Create(staff.Find(responsibleName), responsibleName);
        if (responsible.IsFailure) return responsible.Error!;

        var total = DealTotal.Create(agreement.Total ?? lines.Sum(x => x.Total), agreement.Currency);
        if (total.IsFailure) return total.Error!;

        var details = DealDetails.Create(
            Cut(agreement.Title, Deal.TitleMaxLength) ?? $"Угода #{agreement.Id}",
            client.Value,
            responsible.Value,
            Cut(agreement.FunnelName, Deal.NameMaxLength),
            Cut(agreement.StageName, Deal.NameMaxLength),
            total.Value,
            0m,
            agreement.Comment,
            Cut(agreement.Result, Deal.NameMaxLength),
            agreement.CreatedAt ?? fallbackOpenedAt,
            agreement.ClosedAt);
        if (details.IsFailure) return details.Error!;
        return (details.Value, lines);
    }

    private static string? Cut(string? value, int max)
    {
        var text = Deal.Clean(value);
        return text is null || text.Length <= max ? text : text[..max];
    }
}
