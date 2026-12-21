using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Identifiers.People;
using Deals.Domain.Deals.KeepinCrm;
using Deals.Domain.Deals.ValueObjects;

namespace Deals.Domain.Deals;

/// <summary>
/// A deal of «Угоди» (DEAL-001): what was sold or discussed with a client, at which stage, for how much, and its lines.
/// A deal is made in Brevi (DEAL-002, <c>Deal.Editing.cs</c>) or imported from KeepinCRM (DEAL-001, <c>KeepinCrm/</c>);
/// both are edited in Brevi, and an edit wins over later KeepinCRM snapshots. The client lives in «Контрагенти › Клієнти» (Counterparties) and is kept by public id and a name snapshot,
/// without a foreign key.
/// </summary>
public sealed partial class Deal : IAggregateRoot
{
    public const int TitleMaxLength = 500;
    public const int NameMaxLength = 300;
    public const int MaxLines = 500;

    private readonly List<DealLine> _lines = [];

    private Deal()
    {
        Title = string.Empty;
    }

    private Deal(DealId id, DateTimeOffset now)
    {
        Id = id;
        Title = string.Empty;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public DealId Id { get; private set; }
    public string Title { get; private set; }
    public Guid? CustomerPublicId { get; private set; }

    /// <summary>The client's name when the deal was saved: from «Клієнти» when linked, else from the source.</summary>
    public string? CustomerName { get; private set; }

    /// <summary>The client's legal entity the deal is with, as it was when chosen (CP-004 R-05); null when not chosen.</summary>
    public CustomerLegalEntityId? LegalEntityId { get; private set; }
    public string? LegalEntityName { get; private set; }
    public string? LegalEntityTaxCode { get; private set; }

    /// <summary>The Brevi employee responsible for the deal (DEAL-003 D3); null for a KeepinCRM name that matched no one.</summary>
    public UserId? ResponsibleUserId { get; private set; }

    /// <summary>The responsible's name when the deal was saved.</summary>
    public string? ResponsibleName { get; private set; }
    public string? FunnelName { get; private set; }
    public string? StageName { get; private set; }
    public DealTotal Total { get; private set; }

    /// <summary>Retro bonus in the deal's currency, 0 to <see cref="Total"/> (DEAL-003 D1).</summary>
    public decimal RetroBonus { get; private set; }

    /// <summary>The sum the manager's salary is counted from: the deal's sum without the retro bonus.</summary>
    public decimal SalaryBase => Total.Amount - RetroBonus;

    public string? Comment { get; private set; }
    public string? Result { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Concurrency token: every change adds one, so two writers of the same deal cannot both save.</summary>
    public int Version { get; private set; }

    public IReadOnlyList<DealLine> Lines => _lines;

    /// <summary>Trimmed text of a deal field; empty means not set.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Puts the details and lines in place; true when anything differed. All checks run before the call.</summary>
    private bool Apply(DealDetails details, IReadOnlyList<DealLineContent> lines, DateTimeOffset now)
    {
        var changed = !SameDetails(details) || !SameLines(lines);
        if (!changed) return false;

        Title = details.Title;
        CustomerPublicId = details.Customer.PublicId;
        CustomerName = details.Customer.Name;
        LegalEntityId = details.Customer.LegalEntity?.Id;
        LegalEntityName = details.Customer.LegalEntity?.Name;
        LegalEntityTaxCode = details.Customer.LegalEntity?.TaxCode;
        ResponsibleUserId = details.Responsible.UserId;
        ResponsibleName = details.Responsible.Name;
        FunnelName = details.FunnelName;
        StageName = details.StageName;
        Total = details.Total;
        RetroBonus = details.RetroBonus;
        Comment = details.Comment;
        Result = details.Result;
        OpenedAt = details.OpenedAt;
        ClosedAt = details.ClosedAt;
        if (!SameLines(lines))
        {
            _lines.Clear();
            for (var i = 0; i < lines.Count; i++) _lines.Add(new DealLine(Id, i + 1, lines[i]));
        }

        UpdatedAt = now;
        Version++;
        return true;
    }

    internal static DomainResult CheckLines(IReadOnlyList<DealLineContent> lines) =>
        DomainResult.Ensure(lines.Count <= MaxLines, () => DealErrors.TooManyLines);

    private bool SameDetails(DealDetails details) =>
        Title == details.Title
        && CustomerPublicId == details.Customer.PublicId
        && CustomerName == details.Customer.Name
        && LegalEntityId == details.Customer.LegalEntity?.Id
        && ResponsibleUserId == details.Responsible.UserId
        && ResponsibleName == details.Responsible.Name
        && FunnelName == details.FunnelName
        && StageName == details.StageName
        && Total == details.Total
        && RetroBonus == details.RetroBonus
        && Comment == details.Comment
        && Result == details.Result
        && OpenedAt == details.OpenedAt
        && ClosedAt == details.ClosedAt;

    private bool SameLines(IReadOnlyList<DealLineContent> lines) =>
        _lines.Count == lines.Count && _lines.OrderBy(x => x.Position).Select(x => x.Content).SequenceEqual(lines);
}
