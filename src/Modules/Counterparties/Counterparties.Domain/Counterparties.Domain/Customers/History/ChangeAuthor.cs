using BuildingBlocks.Domain.Identifiers.People;

namespace Counterparties.Domain.Customers.History;

/// <summary>Who changed a client card: a staff account, or the KeepinCRM sync when <see cref="UserId"/> is null (CP-002 R-06).</summary>
public readonly record struct ChangeAuthor(int? UserId)
{
    public static ChangeAuthor KeepinCrm => new((int?)null);

    public static ChangeAuthor Staff(UserId user)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(user.Value);
        return new ChangeAuthor(user.Value);
    }

    public bool IsKeepinCrm => UserId is null;
}
