namespace Telephony.Domain.Sync;

/// <summary>
/// One request of Binotel's call list: from <see cref="From"/> up to <see cref="To"/>, never longer than
/// <see cref="CallSync.MaxWindow"/> (Binotel's 24-hour limit, TEL-001 D4).
/// </summary>
public readonly record struct CallWindow(DateTimeOffset From, DateTimeOffset To, CallWindowKind Kind);
