namespace Deals.Domain.Stages;

/// <summary>Identity of <see cref="DealStage"/>; a version 7 GUID made by the code.</summary>
public readonly record struct DealStageId(Guid Value)
{
    public static DealStageId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
