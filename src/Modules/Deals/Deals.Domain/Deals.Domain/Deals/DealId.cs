namespace Deals.Domain.Deals;

/// <summary>Identity of <see cref="Deal"/>; a version 7 GUID made by the code, so the admin can link to a deal.</summary>
public readonly record struct DealId(Guid Value)
{
    public static DealId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
