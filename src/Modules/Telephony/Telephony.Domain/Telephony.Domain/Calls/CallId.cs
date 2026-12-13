namespace Telephony.Domain.Calls;

/// <summary>Identity of <see cref="Call"/>; a version 7 GUID made by the code.</summary>
public readonly record struct CallId(Guid Value)
{
    public static CallId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
