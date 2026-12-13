using BuildingBlocks.Domain.Results;
using BuildingBlocks.Domain.Entity;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.Sources;

namespace Counterparties.Domain.Customers.Contacts;

public sealed class CustomerContact : BaseEntity<CustomerContactId>
{
    public Guid PublicId { get; private set; } = Guid.NewGuid();
    public CustomerId CustomerId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Position { get; private set; }
    public bool Active { get; private set; } = true;
    public bool IsPrimary { get; private set; }
    /// <summary>The contact's key in KeepinCRM (CP-002 R-02); null for a contact added in Brevi.</summary>
    public string? SourceKey { get; private set; }
    /// <summary>What the sync last wrote into this contact (CP-002 R-04).</summary>
    public SourceFingerprint? SourceFingerprint { get; private set; }
    private readonly List<CustomerChannel> _channels = [];
    public IReadOnlyCollection<CustomerChannel> Channels => _channels;

    private CustomerContact() { }

    internal static DomainResult<CustomerContact> Create(string name, string? position, bool active, bool primary,
        IEnumerable<CustomerChannel> channels)
    {
        var contact = new CustomerContact();
        var revised = contact.Revise(name, position, active, primary, channels);
        return revised.IsFailure ? revised.Error! : contact;
    }

    internal DomainResult Revise(string name, string? position, bool active, bool primary, IEnumerable<CustomerChannel> channels)
    {
        var cleanName = CustomerText.Required(name, 300, "name");
        if (cleanName.IsFailure) return cleanName.Error!;
        var cleanPosition = CustomerText.Optional(position, 200, "position");
        if (cleanPosition.IsFailure) return cleanPosition.Error!;
        var incoming = channels.ToList();
        if (incoming.Count > CustomerErrors.MaxChannels || incoming.GroupBy(x => (x.Kind, x.NormalizedValue)).Any(x => x.Count() > 1))
            return CustomerErrors.ChannelsDuplicateOrTooMany();
        Name = cleanName.Value;
        Position = cleanPosition.Value;
        Active = active;
        IsPrimary = active && primary;
        _channels.Clear();
        _channels.AddRange(incoming);
        return DomainResult.Success();
    }

    internal void MoveTo(CustomerId customerId) => CustomerId = customerId;

    public CustomerContactSnapshot Snapshot() => new(Name, Position, Join("phone"), Join("email"), Active, IsPrimary);

    internal bool Matches(string name, string? position, bool active, IReadOnlyList<CustomerChannel> channels) =>
        Fingerprint() == Fingerprint(name, position, active, channels);

    internal bool IsEditedSinceSync() => SourceFingerprint is { } last && last != Fingerprint();

    internal void LinkSource(string sourceKey)
    {
        SourceKey = sourceKey;
        MarkSynced();
    }

    internal void MarkSynced() => SourceFingerprint = Fingerprint();

    private SourceFingerprint Fingerprint() => Fingerprint(Name, Position, Active, Channels);

    private static SourceFingerprint Fingerprint(string name, string? position, bool active,
        IEnumerable<CustomerChannel> channels) =>
        Sources.SourceFingerprint.Of([name.Trim(), position?.Trim() ?? "", active ? "1" : "0",
            .. channels.Select(x => $"{x.Kind}:{x.NormalizedValue}").Order(StringComparer.Ordinal)]);

    private string? Join(string kind)
    {
        var values = Channels.Where(x => x.Kind == kind).Select(x => x.Value).ToArray();
        return values.Length == 0 ? null : string.Join(", ", values);
    }

    internal void ClearPrimary() => IsPrimary = false;
}
