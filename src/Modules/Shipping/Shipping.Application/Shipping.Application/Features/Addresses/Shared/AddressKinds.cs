namespace Shipping.Application.Features.Addresses.Shared;

/// <summary>The API names of <see cref="DeliveryKind"/>: <c>branch</c>, <c>postomat</c>, <c>courier</c>.</summary>
public static class AddressKinds
{
    public const string Branch = "branch";
    public const string Postomat = "postomat";
    public const string Courier = "courier";

    /// <summary>The kind by its API name; an unknown name is an undefined kind the domain refuses.</summary>
    public static DeliveryKind Parse(string? name) => name?.Trim().ToLowerInvariant() switch
    {
        Branch => DeliveryKind.Branch,
        Postomat => DeliveryKind.Postomat,
        Courier => DeliveryKind.Courier,
        _ => 0
    };

    public static string Name(DeliveryKind kind) => kind switch
    {
        DeliveryKind.Branch => Branch,
        DeliveryKind.Postomat => Postomat,
        _ => Courier
    };
}
