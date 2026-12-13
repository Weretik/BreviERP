namespace Telephony.Domain.Lines;

/// <summary>Identity of <see cref="InternalLine"/>; a version 7 GUID made by the code.</summary>
public readonly record struct InternalLineId(Guid Value)
{
    public static InternalLineId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
