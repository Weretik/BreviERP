namespace Deals.Domain.Deals.ValueObjects;

/// <summary>
/// What a deal says, apart from its lines: title, client, people and stage as the source names them, sum, comment and
/// result. Compared by value, so a refresh knows whether anything changed.
/// </summary>
public readonly record struct DealDetails
{
    private DealDetails(string title, DealCustomer customer, string? responsibleName, string? funnelName,
        string? stageName, DealTotal total, string? comment, string? result, DateTimeOffset openedAt,
        DateTimeOffset? closedAt)
    {
        Title = title;
        Customer = customer;
        ResponsibleName = responsibleName;
        FunnelName = funnelName;
        StageName = stageName;
        Total = total;
        Comment = comment;
        Result = result;
        OpenedAt = openedAt;
        ClosedAt = closedAt;
    }

    public string Title { get; }
    public DealCustomer Customer { get; }
    public string? ResponsibleName { get; }
    public string? FunnelName { get; }
    public string? StageName { get; }
    public DealTotal Total { get; }
    public string? Comment { get; }

    /// <summary>How the deal ended, as the source says it (for KeepinCRM «successful», «failed», «archived»); null while open.</summary>
    public string? Result { get; }

    /// <summary>When the deal was opened in its source (KeepinCRM <c>created_at</c>); the list sorts by it.</summary>
    public DateTimeOffset OpenedAt { get; }

    public DateTimeOffset? ClosedAt { get; }

    public static DomainResult<DealDetails> Create(string? title, DealCustomer customer, string? responsibleName,
        string? funnelName, string? stageName, DealTotal total, string? comment, string? result,
        DateTimeOffset openedAt, DateTimeOffset? closedAt)
    {
        var name = Deal.Clean(title);
        if (name is null) return DealErrors.TitleRequired;
        if (name.Length > Deal.TitleMaxLength) return DealErrors.TitleTooLong;
        var responsible = Deal.Clean(responsibleName);
        var funnel = Deal.Clean(funnelName);
        var stage = Deal.Clean(stageName);
        var outcome = Deal.Clean(result);
        if (new[] { responsible, funnel, stage, outcome }.Any(x => x?.Length > Deal.NameMaxLength))
            return DealErrors.NameTooLong;
        return new DealDetails(name, customer, responsible, funnel, stage, total, Deal.Clean(comment), outcome,
            openedAt.ToUniversalTime(), closedAt?.ToUniversalTime());
    }
}
