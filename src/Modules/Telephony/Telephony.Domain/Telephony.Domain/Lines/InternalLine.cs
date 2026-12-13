using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Identifiers.People;

namespace Telephony.Domain.Lines;

/// <summary>
/// An internal number of Binotel tied to a Brevi staff member, so calls of that line show the manager's name
/// (TEL-001 D6, R-09). The name is saved with the mapping: a blocked account keeps its name on old calls. Changing a
/// mapping changes no call.
/// </summary>
public sealed class InternalLine : IAggregateRoot
{
    public const int StaffNameMaxLength = 200;

    private InternalLine()
    {
        Number = string.Empty;
        StaffName = string.Empty;
    }

    private InternalLine(InternalLineId id, InternalNumber number, DateTimeOffset now)
    {
        Id = id;
        Number = number.Value;
        StaffName = string.Empty;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public InternalLineId Id { get; private set; }
    /// <summary>The line's digits, checked by <see cref="InternalNumber"/>; unique among lines.</summary>
    public string Number { get; private set; }
    public UserId StaffUserId { get; private set; }
    public string StaffName { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public int Version { get; private set; }

    public static DomainResult<InternalLine> Create(string? number, UserId staffUserId, string? staffName,
        DateTimeOffset now)
    {
        var parsed = InternalNumber.Create(number);
        if (parsed.IsFailure) return parsed.Error!;
        var line = new InternalLine(InternalLineId.New(now), parsed.Value, now);
        var assigned = line.Assign(staffUserId, staffName);
        return assigned.IsFailure ? assigned.Error! : line;
    }

    /// <summary>Ties the line to another staff member; false when it is the same person under the same name.</summary>
    public DomainResult<bool> Reassign(UserId staffUserId, string? staffName, DateTimeOffset now)
    {
        if (StaffUserId == staffUserId && StaffName == staffName?.Trim()) return false;
        var assigned = Assign(staffUserId, staffName);
        if (assigned.IsFailure) return assigned.Error!;
        UpdatedAt = now;
        Version++;
        return true;
    }

    private DomainResult Assign(UserId staffUserId, string? staffName)
    {
        if (staffUserId.Value <= 0) return InternalLineErrors.StaffRequired;
        var name = staffName?.Trim();
        if (string.IsNullOrEmpty(name)) return InternalLineErrors.StaffNameRequired;
        StaffUserId = staffUserId;
        StaffName = name.Length <= StaffNameMaxLength ? name : name[..StaffNameMaxLength];
        return DomainResult.Success();
    }
}
