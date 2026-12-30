namespace BuildingBlocks.Domain.Identifiers.Orders;

/// <summary>
/// A deal of «Угоди»; a version 7 GUID made by the code, so the admin can link to it. Deals owns it; ManagerPayroll keeps
/// it on a paid salary. Shared kernel (ADR-0020).
/// </summary>
public readonly record struct DealId(Guid Value)
{
    public static DealId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
