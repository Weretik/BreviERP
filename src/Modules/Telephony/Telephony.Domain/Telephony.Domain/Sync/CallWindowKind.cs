namespace Telephony.Domain.Sync;

/// <summary>Which cursor a window moves: the recent period forward or the history backward (TEL-001 R-04).</summary>
public enum CallWindowKind
{
    Recent = 0,
    History = 1
}
