using Correspondence.Application.Abstractions.Cards;

namespace Correspondence.Application.Features.Letters.Shared.Cards;

/// <summary>
/// Finds whose e-mail addresses are (MAIL-001 R-04). A lead that became a client, or is the client's KeepinCRM card,
/// counts as that client. When an active card and a closed one have the same address, only the active one keeps it.
/// </summary>
public sealed class CardResolver(ICustomerCards customers, ILeadCards leads)
{
    public async Task<CardIndex> ResolveAsync(IReadOnlyCollection<string> addresses, CancellationToken cancellationToken)
    {
        if (addresses.Count == 0) return CardIndex.Empty;
        var wanted = addresses.ToHashSet(StringComparer.Ordinal);
        var owners = (await customers.FindByEmailsAsync(wanted, cancellationToken))
            .Select(x => new Owner(x.Email, CardRef.Customer(x.Customer.PublicId), x.Customer.Name, x.Customer.Active))
            .ToList();
        var found = await leads.FindByEmailsAsync(wanted, cancellationToken);
        var clients = await FindClientsAsync(found, cancellationToken);
        foreach (var lead in found)
        {
            var client = clients.GetValueOrDefault(lead.Id);
            owners.AddRange(lead.Emails.Where(wanted.Contains).Select(email => client is null
                ? new Owner(email, CardRef.Lead(lead.Id), lead.Name, lead.Open)
                : new Owner(email, CardRef.Customer(client.PublicId), client.Name, client.Active)));
        }

        return Index(owners);
    }

    /// <summary>The card a lead's letters are in: its own, or the client it is now.</summary>
    public async Task<CardRef> CardOfAsync(LeadCard lead, CancellationToken cancellationToken) =>
        (await FindClientsAsync([lead], cancellationToken)).GetValueOrDefault(lead.Id) is { } client
            ? CardRef.Customer(client.PublicId)
            : CardRef.Lead(lead.Id);

    private async Task<Dictionary<LeadId, CustomerName>> FindClientsAsync(IReadOnlyList<LeadCard> found,
        CancellationToken cancellationToken)
    {
        var converted = found.Select(x => x.CustomerPublicId).OfType<Guid>().Distinct().ToArray();
        var current = converted.Length == 0 ? null : await customers.FindCurrentAsync(converted, cancellationToken);
        var keepinIds = found.Select(x => x.KeepinId).OfType<string>().Distinct().ToArray();
        var linked = keepinIds.Length == 0 ? null : await customers.FindByKeepinIdsAsync(keepinIds, cancellationToken);

        var clients = new Dictionary<LeadId, CustomerName>();
        foreach (var lead in found)
        {
            var client = lead.CustomerPublicId is { } id ? current?.GetValueOrDefault(id) : null;
            client ??= lead.KeepinId is { } keepinId ? linked?.GetValueOrDefault(keepinId) : null;
            if (client is not null) clients[lead.Id] = client;
        }

        return clients;
    }

    private static CardIndex Index(List<Owner> owners)
    {
        var cards = owners.GroupBy(x => x.Email, StringComparer.Ordinal).ToDictionary(x => x.Key, x =>
        {
            var active = x.Any(owner => owner.Active);
            return (IReadOnlyList<CardRef>)x.Where(owner => owner.Active || !active).Select(owner => owner.Card)
                .Distinct().ToArray();
        }, StringComparer.Ordinal);
        return new CardIndex(cards, owners.DistinctBy(x => x.Card).ToDictionary(x => x.Card, x => x.Name));
    }

    private sealed record Owner(string Email, CardRef Card, string Name, bool Active);
}
