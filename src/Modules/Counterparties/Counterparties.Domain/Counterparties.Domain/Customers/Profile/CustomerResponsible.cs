using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;

namespace Counterparties.Domain.Customers.Profile;

/// <summary>
/// «Відповідальний менеджер» of a client (CP-002 R-10): a Brevi staff account kept as <see cref="UserId"/> without a
/// foreign key, with its name as it was when saved. A KeepinCRM name that matched no employee is the name only. It does
/// not decide who may open the card: that stays <see cref="Customer.OwnerId"/>.
/// </summary>
public readonly record struct CustomerResponsible
{
    public const int NameMaxLength = 200;

    private CustomerResponsible(UserId? userId, string? name)
    {
        UserId = userId;
        Name = name;
    }

    public UserId? UserId { get; }
    public string? Name { get; }

    public static CustomerResponsible None => default;

    public static DomainResult<CustomerResponsible> Create(UserId? userId, string? name)
    {
        var text = string.IsNullOrWhiteSpace(name) ? null : string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (text?.Length > NameMaxLength) return CustomerErrors.TooLong("Відповідальний менеджер", NameMaxLength);
        if (userId is { Value: <= 0 }) return CustomerErrors.ResponsibleNotFound();
        if (userId is not null && text is null) return CustomerErrors.ResponsibleNotFound();
        return new CustomerResponsible(userId, text);
    }
}
