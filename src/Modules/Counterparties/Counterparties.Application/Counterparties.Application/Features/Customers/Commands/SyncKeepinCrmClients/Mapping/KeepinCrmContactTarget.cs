using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;

namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Mapping;

/// <summary>
/// The contacts a KeepinCRM client becomes (CP-002 R-02): the main one (the client's person, phones and e-mails) and one per
/// contact person. A contact person with the main person's name adds its channels to the main contact.
/// </summary>
internal sealed record KeepinCrmContactTarget(string Key, string Name, string? Position, bool IsMain,
    IReadOnlyList<string> Phones, IReadOnlyList<string> Emails)
{
    private const int PositionMax = 200;

    public static IReadOnlyList<KeepinCrmContactTarget> ListFrom(KeepinCrmClientSnapshot snapshot)
    {
        var id = snapshot.KeepinCrmId;
        var client = KeepinCrmClientTarget.From(snapshot);
        var person = KeepinCrmClientTarget.Clean(snapshot.Person);
        var mainName = KeepinCrmClientTarget.Cut(person ?? client.Name);
        var phones = snapshot.Phones.ToList();
        var emails = snapshot.Emails.ToList();
        var others = new List<KeepinCrmContactTarget>();
        var keys = new HashSet<string>();
        foreach (var contact in snapshot.Contacts ?? [])
        {
            var name = KeepinCrmClientTarget.Clean(contact.Name);
            if (name is not null && person is not null && Same(name, person))
            {
                phones.AddRange(contact.Phones);
                emails.AddRange(contact.Emails);
                continue;
            }

            if (name is null && contact.Phones.Count == 0 && contact.Emails.Count == 0) continue;
            var local = KeepinCrmClientTarget.Clean(contact.Id) is { } contactId
                ? $"contact:{contactId}"
                : $"contact-name:{CustomerText.Normalize(name ?? string.Join(",", contact.Phones.Concat(contact.Emails)))}";
            var key = KeepinCrmClientIdentity.SourceKey(id, local);
            if (!keys.Add(key)) continue;
            var position = KeepinCrmClientTarget.Clean(contact.Position);
            others.Add(new KeepinCrmContactTarget(key, KeepinCrmClientTarget.Cut(name ?? "Контакт KeepinCRM"),
                position is null || position.Length <= PositionMax ? position : position[..PositionMax].TrimEnd(),
                false, contact.Phones, contact.Emails));
        }

        return [new KeepinCrmContactTarget(KeepinCrmClientIdentity.SourceKey(id, "client"), mainName, null, true, phones, emails),
            .. others];
    }

    /// <summary>Valid, distinct phones then e-mails, at most 10; KeepinCRM values Brevi cannot accept are skipped.</summary>
    public IReadOnlyList<CustomerChannel> Channels()
    {
        var result = new List<CustomerChannel>();
        var keys = new HashSet<string>();
        foreach (var (kind, value) in Phones.Select(x => ("phone", x)).Concat(Emails.Select(x => ("email", x))))
        {
            if (result.Count == CustomerErrors.MaxChannels) break;
            var created = CustomerChannel.Create(kind, value);
            if (created.IsFailure) continue;
            var channel = created.Value;
            if (keys.Add($"{channel.Kind}:{channel.NormalizedValue}"))
                result.Add(channel);
        }

        return result;
    }

    private static bool Same(string left, string right) => CustomerText.Normalize(left) == CustomerText.Normalize(right);
}
