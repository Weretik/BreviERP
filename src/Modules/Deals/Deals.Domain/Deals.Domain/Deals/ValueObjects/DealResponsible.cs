using BuildingBlocks.Domain.Identifiers.People;

namespace Deals.Domain.Deals.ValueObjects;

/// <summary>
/// Who is responsible for a deal (DEAL-003 D3): a Brevi staff account, kept as <see cref="UserId"/> without a foreign
/// key, and the name as it was when the deal was saved. A KeepinCRM name that matched no employee is the name only.
/// </summary>
public readonly record struct DealResponsible
{
    private DealResponsible(UserId? userId, string? name)
    {
        UserId = userId;
        Name = name;
    }

    public UserId? UserId { get; }
    public string? Name { get; }

    public static DealResponsible None => default;

    public static DomainResult<DealResponsible> Create(UserId? userId, string? name)
    {
        var text = Deal.Clean(name);
        if (text?.Length > Deal.NameMaxLength) return DealErrors.NameTooLong;
        if (userId is { Value: <= 0 }) return DealErrors.ResponsibleNotFound;
        return new DealResponsible(userId, text);
    }
}
