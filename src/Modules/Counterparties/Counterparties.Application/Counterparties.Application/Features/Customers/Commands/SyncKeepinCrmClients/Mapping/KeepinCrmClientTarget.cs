using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;

namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Mapping;

/// <summary>What a KeepinCRM client's details become in Brevi: a company is an organization, a client without one is a person.</summary>
internal sealed record KeepinCrmClientTarget(string Kind, string Name, bool Active)
{
    public const int NameMax = 300;

    public static KeepinCrmClientTarget From(KeepinCrmClientSnapshot snapshot)
    {
        var company = Clean(snapshot.Company);
        var person = Clean(snapshot.Person);
        var name = company ?? person ?? $"Клієнт KeepinCRM {snapshot.KeepinCrmId}";
        return new KeepinCrmClientTarget(company is null ? "person" : "organization", Cut(name), !snapshot.Archived);
    }

    public static string? Clean(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    public static string Cut(string value) => value.Length <= NameMax ? value : value[..NameMax].TrimEnd();
}
