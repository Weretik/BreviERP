namespace Deals.Domain.Deals.ValueObjects;

/// <summary>
/// What a deal says, apart from its lines: title, client, responsible, funnel and stage, sum and retro bonus, comment
/// and result. Compared by value, so a refresh knows whether anything changed.
/// </summary>
public readonly record struct DealDetails
{
    private DealDetails(string title, DealCustomer customer, DealResponsible responsible, string? funnelName,
        string? stageName, DealTotal total, decimal retroBonus, string? comment, string? result, DateTimeOffset openedAt,
        DateTimeOffset? closedAt)
    {
        Title = title;
        Customer = customer;
        Responsible = responsible;
        FunnelName = funnelName;
        StageName = stageName;
        Total = total;
        RetroBonus = retroBonus;
        Comment = comment;
        Result = result;
        OpenedAt = openedAt;
        ClosedAt = closedAt;
    }

    public string Title { get; }
    public DealCustomer Customer { get; }
    public DealResponsible Responsible { get; }
    public string? FunnelName { get; }
    public string? StageName { get; }
    public DealTotal Total { get; }

    /// <summary>
    /// The retro bonus paid back to the client, in the deal's currency (DEAL-003 D1): 0 to the sum. The manager's salary
    /// is counted from the sum without it.
    /// </summary>
    public decimal RetroBonus { get; }

    public string? Comment { get; }

    /// <summary>How the deal ended, as the source says it (for KeepinCRM «successful», «failed», «archived»); null while open.</summary>
    public string? Result { get; }

    /// <summary>When the deal was opened in its source (KeepinCRM <c>created_at</c>); the list sorts by it.</summary>
    public DateTimeOffset OpenedAt { get; }

    public DateTimeOffset? ClosedAt { get; }

    public static DomainResult<DealDetails> Create(string? title, DealCustomer customer, DealResponsible responsible,
        string? funnelName, string? stageName, DealTotal total, decimal retroBonus, string? comment, string? result,
        DateTimeOffset openedAt, DateTimeOffset? closedAt)
    {
        var name = Deal.Clean(title);
        if (name is null) return DealErrors.TitleRequired;
        if (name.Length > Deal.TitleMaxLength) return DealErrors.TitleTooLong;
        var funnel = Deal.Clean(funnelName);
        var stage = Deal.Clean(stageName);
        var outcome = Deal.Clean(result);
        if (new[] { funnel, stage, outcome }.Any(x => x?.Length > Deal.NameMaxLength))
            return DealErrors.NameTooLong;
        var bonus = decimal.Round(retroBonus, 2, MidpointRounding.AwayFromZero);
        if (bonus < 0) return DealErrors.RetroBonusNegative;
        if (bonus > 0 && bonus > total.Amount) return DealErrors.RetroBonusAboveTotal;
        return new DealDetails(name, customer, responsible, funnel, stage, total, bonus, Deal.Clean(comment), outcome,
            openedAt.ToUniversalTime(), closedAt?.ToUniversalTime());
    }
}
