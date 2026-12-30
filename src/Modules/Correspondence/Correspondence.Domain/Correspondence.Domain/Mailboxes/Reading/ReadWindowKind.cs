namespace Correspondence.Domain.Mailboxes.Reading;

/// <summary>Which end of the mailbox a window moves: new letters forward or the history backward (MAIL-001 R-12).</summary>
public enum ReadWindowKind
{
    Recent = 0,
    History = 1
}
