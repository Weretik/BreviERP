using BuildingBlocks.Domain.Entity;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;

namespace Counterparties.Domain.Customers.History;

/// <summary>
/// One line of a client card's history (CP-002 R-06): when, who, what. Written only by the <see cref="Customer"/> root
/// in the same save as the change, never edited or deleted, and read through the query side.
/// </summary>
public sealed class CustomerChange : BaseEntity<CustomerChangeId>
{
    public const int SubjectMaxLength = 300;
    public const int ValueMaxLength = 1000;

    public CustomerId CustomerId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    /// <summary>The staff account; null for the KeepinCRM sync.</summary>
    public int? AuthorUserId { get; private set; }
    public string Action { get; private set; } = null!;
    /// <summary>The contact or merged client the line is about; null for the client's own details.</summary>
    public string? Subject { get; private set; }
    public IReadOnlyList<CustomerFieldChange> Changes { get; private set; } = [];

    private CustomerChange() { }

    internal static CustomerChange Of(ChangeAuthor author, string action, string? subject,
        IReadOnlyList<CustomerFieldChange> changes, DateTimeOffset now) => new()
    {
        OccurredAt = now,
        AuthorUserId = author.UserId,
        Action = action,
        Subject = Cut(subject, SubjectMaxLength),
        Changes = changes.Select(x => new CustomerFieldChange(x.Field, Cut(x.From, ValueMaxLength), Cut(x.To, ValueMaxLength)))
            .ToArray(),
    };

    private static string? Cut(string? value, int max) => value is null || value.Length <= max ? value : value[..max];
}
