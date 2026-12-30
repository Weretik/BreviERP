namespace Correspondence.Domain.Letters;

/// <summary>Identity of <see cref="Letter"/>; a version 7 GUID made by the code.</summary>
public readonly record struct LetterId(Guid Value)
{
    public static LetterId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
