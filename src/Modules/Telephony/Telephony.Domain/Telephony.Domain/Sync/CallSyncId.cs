namespace Telephony.Domain.Sync;

/// <summary>Identity of <see cref="CallSync"/>; there is one row, <see cref="Single"/>.</summary>
public readonly record struct CallSyncId(int Value)
{
    public static CallSyncId Single { get; } = new(1);
}
